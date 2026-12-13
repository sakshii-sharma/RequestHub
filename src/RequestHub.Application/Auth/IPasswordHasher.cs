using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Application.Auth
{
    public interface IPasswordHasher
    {
        // method to hash a password & verify a password against a hash

        string Hash(string inputPassword);
        bool Verify(string inputPassword, string hashedPassword);
    }
}
