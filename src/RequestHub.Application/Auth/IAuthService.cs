using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Application.Auth
{
    public interface IAuthService
    {
        public Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    }
}
