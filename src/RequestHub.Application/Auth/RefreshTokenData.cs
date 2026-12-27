
namespace RequestHub.Application.Auth
{
    public record RefreshTokenData(string Token, string Hash, DateTime ExpiresAt);
}
