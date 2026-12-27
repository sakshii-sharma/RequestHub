using RequestHub.Domain.Entities;

namespace RequestHub.Application.Auth
{
    public interface ITokenService
    {
        string CreateAccessToken(User user, IReadOnlyCollection<string> roles);
        RefreshTokenData CreateRefreshToken(DateTime now);
        string HashToken(string token);
    }
}
