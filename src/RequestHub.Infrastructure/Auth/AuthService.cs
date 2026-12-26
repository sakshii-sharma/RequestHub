using Microsoft.EntityFrameworkCore;
using RequestHub.Application.Auth;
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
            await _db.SaveChangesAsync(cancellationToken);

            // generating jwt access token
            var roles = user.Roles.Select(r => r.Name.ToString()).ToList();
            var accessToken = _tokenService.CreateAccessToken(user, roles);

            return LoginResult.Success(new LoginResponse
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Roles = roles,
                AccessToken = accessToken
            });
        }


    }
}
