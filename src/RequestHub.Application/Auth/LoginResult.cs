using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Application.Auth
{
    public class LoginResult
    {
        public LoginStatus Status { get; private set; }
        public LoginResponse? Response { get; private set; }
        public DateTime? LockoutEnd { get; private set; }


        // private constructor: nobody outside this class can write new LoginResult()
        private LoginResult() { }

        public static LoginResult Success(LoginResponse response)
        {
            return new LoginResult
            {
                Status = LoginStatus.Success,
                Response = response
            };
        }


        public static LoginResult InvalidCredentials()
        {
            return new LoginResult
            {
                Status = LoginStatus.InvalidCredentials
            };
        }

        public static LoginResult AccountLocked(DateTime lockoutEnd)
        {
            return new LoginResult
            {
                Status = LoginStatus.AccountLocked,
                LockoutEnd = lockoutEnd
            };
        }
    }
}
