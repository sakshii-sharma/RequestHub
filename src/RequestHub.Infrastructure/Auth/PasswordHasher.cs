using RequestHub.Application.Auth;
using static BCrypt.Net.BCrypt;
using BCrypt.Net;

namespace RequestHub.Infrastructure.Auth
{
    public class PasswordHasher : IPasswordHasher
    {
        private const int WorkFactor = 12;

        public string Hash(string inputPassword)
        {
            ArgumentException.ThrowIfNullOrEmpty(inputPassword);
            return EnhancedHashPassword(inputPassword, WorkFactor);
        }

        public bool Verify(string inputPassword, string hashedPassword)
        {
            if (string.IsNullOrEmpty(inputPassword) || string.IsNullOrEmpty(hashedPassword))
            {
                return false;
            }

            try
            {
                return EnhancedVerify(inputPassword, hashedPassword);
            }
            catch(SaltParseException)
            {
                return false;
            }
        }
    }
}
