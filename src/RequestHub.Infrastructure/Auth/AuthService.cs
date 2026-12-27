using Microsoft.EntityFrameworkCore;
using RequestHub.Application.Auth;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Infrastructure.Auth
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly IPasswordHasher _hasher;
        private readonly ITokenService _tokenService;
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 15;

        public AuthService(AppDbContext db, IPasswordHasher hasher, ITokenService tokenService)
        {
            _db = db;
            _hasher = hasher;
            _tokenService = tokenService;
        }

        public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
        {
            // normalising email: because the seeder stores emails trimmed and lowercase
            var email = request.Email.Trim().ToLowerInvariant();
            string password = request.Password;

            var user = await _db.Users
                                .Include(u => u.Roles)
                                .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

            // unknown email or disabled account: generic failure
            if (user is null || !user.IsActive)
            {
                return LoginResult.InvalidCredentials();
            }

            var now = DateTime.UtcNow;

            // locked: tell the caller until when. Password is not even checked.
            if (user.LockoutEnd.HasValue && user.LockoutEnd > now)
            {
                return LoginResult.AccountLocked(user.LockoutEnd.Value);
            }

            // verifying password and updating failed login count or lockout end time accordingly
            bool isMatch = _hasher.Verify(password, user.PasswordHash);
            if (!isMatch)
            {
                user.FailedLoginCount += 1;
                if (user.FailedLoginCount >= MaxFailedAttempts)
                {
                    user.FailedLoginCount = 0;
                    user.LockoutEnd = now.AddMinutes(LockoutMinutes);
                }

                user.UpdatedAt = now;
                await _db.SaveChangesAsync(cancellationToken);
                return LoginResult.InvalidCredentials();
            }

            // right password: the failure state cleared
            user.FailedLoginCount = 0;
            user.LockoutEnd = null;
            user.UpdatedAt = now;

            // create both tokens, then ONE save for the reset and the new refresh token - atomicity ( all or nothing saved )
            var (response, _) = IssueTokens(user, now);
            await _db.SaveChangesAsync(cancellationToken);

            return LoginResult.Success(response);
        }


        public async Task<LoginResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
        {
            var hash = _tokenService.HashToken(refreshToken);
            var now = DateTime.UtcNow;

            var stored = await _db.RefreshTokens
                .Include(t => t.User).ThenInclude(u => u.Roles)
                .FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

            // unknown token
            if (stored is null)
            {
                return null;
            }

            // already revoked
            if (stored.RevokedAt.HasValue)
            {
                // it was replaced by a newer token, so someone is replaying an old one: possible theft
                if (stored.ReplacedByTokenHash is not null)
                {
                    await RevokeAllActiveTokensAsync(stored.UserId, now, cancellationToken);
                }

                return null;
            }

            if (stored.ExpiresAt <= now || !stored.User.IsActive)
            {
                return null;
            }

            // rotation: issue a new pair, retire the old refresh token, save everything together
            var (response, newHash) = IssueTokens(stored.User, now);
            stored.RevokedAt = now;
            stored.ReplacedByTokenHash = newHash;
            await _db.SaveChangesAsync(cancellationToken);

            return response;
        }

        
        public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
        {
            var hash = _tokenService.HashToken(refreshToken);

            var stored = await _db.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null, cancellationToken);

            // nothing to revoke: still a success, so logging out twice is harmless
            if (stored is null)
            {
                return;
            }

            stored.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        // builds the access token and a new refresh token, and adds the refresh token to the context (no save here)
        private (LoginResponse Response, string RefreshHash) IssueTokens(User user, DateTime now)
        {
            var roles = user.Roles.Select(r => r.Name.ToString()).ToList();
            var accessToken = _tokenService.CreateAccessToken(user, roles);
            var refresh = _tokenService.CreateRefreshToken(now);

            _db.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = refresh.Hash,
                CreatedAt = now,
                ExpiresAt = refresh.ExpiresAt
            });

            var response = new LoginResponse
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Roles = roles,
                AccessToken = accessToken,
                RefreshToken = refresh.Token      // the plain token goes to the client; only the hash is stored
            };

            return (response, refresh.Hash);
        }

        
        private async Task RevokeAllActiveTokensAsync(int userId, DateTime now, CancellationToken cancellationToken)
        {
            var active = await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in active)
            {
                token.RevokedAt = now;
            }

            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}