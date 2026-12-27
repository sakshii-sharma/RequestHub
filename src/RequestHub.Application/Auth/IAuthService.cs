using System;
using System.Collections.Generic;
using System.Text;

namespace RequestHub.Application.Auth
{
    public interface IAuthService
    {
        public Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
        public Task<LoginResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
        public Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
    }
}
