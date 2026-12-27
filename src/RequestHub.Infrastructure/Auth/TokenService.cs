using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using RequestHub.Application.Auth;
using RequestHub.Domain.Entities;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace RequestHub.Infrastructure.Auth
{
    public class TokenService: ITokenService
    {
        private const int MinKeyLength = 32;
        private readonly JwtSettings _settings;


        public TokenService(IOptions<JwtSettings> options)
        {
            _settings = options.Value;

            if( _settings.SecretKey.Length < MinKeyLength)
            {
                throw new ArgumentException($"Secret key must be at least {MinKeyLength} characters long.");
            }
        }


        public string CreateAccessToken(User user, IReadOnlyCollection<string> roles)
        {
            // creating user claims for the token
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Email, user.Email.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            // adding user roles to the claims
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            // creating signing credentials using the secret key
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = _settings.Issuer,
                Audience = _settings.Audience,
                Expires = DateTime.UtcNow.AddMinutes(_settings.AccessTokenMinutes),
                SigningCredentials = creds
            };

            return new JsonWebTokenHandler().CreateToken(descriptor);
        }


        // long random string. It is not a JWT and carries no information.
        public RefreshTokenData CreateRefreshToken(DateTime now)
        {
            var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

            return new RefreshTokenData(token, HashToken(token), now.AddDays(_settings.RefreshTokenDays));
        }


        // SHA-256, because the token is already long random data and needs to look it up by its hash
        public string HashToken(string token)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToHexString(hash);
        }
    }
}


/* Flow of Execution */
// 1. Create user claims
// 2. Add user roles to claims
// 3. Create signing credentials
// 4. Create token descriptor
// 5. Generate and return the access token


/* JWT Creation Process */ 
// 1. Build the claims (facts about the user). sub is the user id, jti is a unique id for this token, and one role claim per role.
// 2. Turn the secret string into a signing key and choosing algo  HMAC-SHA256.
// 3. The descriptor bundles claims, issuer, audience, expiry and signing credentials.
// 4. CreateToken returns the final header.payload.signature string.
