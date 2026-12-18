
namespace RequestHub.Api.Models
{
    // Marker interface to identify responses already wrapped in the ApiResponse envelope
    public interface IApiResponse { }

    // envelope every API response uses
    public class ApiResponse<T> : IApiResponse
    {
        public bool Success { get; private set; }
        public int StatusCode { get; private set; }
        public string Message { get; private set; } = string.Empty;
        public T? Data { get; private set; }

        private ApiResponse() { }

        public static ApiResponse<T> Ok(T data, int statusCode, string message)
        {
            return new ApiResponse<T>
            {
                Success = true,
                StatusCode = statusCode,
                Message = message,
                Data = data
            };
        }

        public static ApiResponse<T> Fail(int statusCode, string message, T? data = default)
        {
            return new ApiResponse<T>
            {
                Success = false,
                StatusCode = statusCode,
                Message = message,
                Data = data
            };
        }
    }

    // Short entry point for callers: ApiResponse.Ok(...) and ApiResponse.Fail(...)
    public static class ApiResponse
    {
        public static ApiResponse<T> Ok<T>(T data, int statusCode = StatusCodes.Status200OK, string message = "Success")
            => ApiResponse<T>.Ok(data, statusCode, message);

        public static ApiResponse<System.Object> Fail(int statusCode, string message, System.Object? data = null)
            => ApiResponse<System.Object>.Fail(statusCode, message, data);
    }
}

