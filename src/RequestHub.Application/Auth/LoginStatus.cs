using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Application.Auth
{
    public enum LoginStatus
    {
        Success = 1,
        InvalidCredentials = 2,
        AccountLocked = 3
    }
}
