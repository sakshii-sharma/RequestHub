using Microsoft.AspNetCore.Mvc;
using RequestHub.Application.Auth;
using RequestHub.Api.Models;

namespace RequestHub.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private const string InvalidLoginMessage = "Invalid email or password.";

        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login( [FromBody] LoginRequest request, CancellationToken cancellationToken )
        {
            var result = await _authService.LoginAsync(request, cancellationToken);

            return result.Status switch
            {
                LoginStatus.Success =>
                    Ok(ApiResponse.Ok(result.Response)),

                LoginStatus.AccountLocked =>
                    AccountLockedResponse(result.LockoutEnd!.Value),

                LoginStatus.InvalidCredentials =>
                    Unauthorized(ApiResponse.Fail(StatusCodes.Status401Unauthorized, InvalidLoginMessage)),

                _ => throw new InvalidOperationException($"Unhandled login status: {result.Status}")
            };
        }

        private IActionResult AccountLockedResponse(DateTime lockoutEnd)
        {
            var minutes = Math.Max((int)Math.Ceiling((lockoutEnd - DateTime.UtcNow).TotalMinutes), 1);

            Response.Headers.RetryAfter = (minutes * 60).ToString();

            return StatusCode(
                StatusCodes.Status429TooManyRequests,
                ApiResponse.Fail( StatusCodes.Status429TooManyRequests, $"Account is temporarily locked. Try again in {minutes} minute(s)." )
            );
        }
    }
}