using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using RequestHub.Api.Models;

namespace RequestHub.Api.Filters
{
    public class ApiResponseFilter : IAlwaysRunResultFilter
    {
        public void OnResultExecuting(ResultExecutingContext context)
        {
            // this only wrap results that carry a body, and skip ones already in the  api response envelope
            if (context.Result is not ObjectResult result || result.Value is IApiResponse)
                return;

            var statusCode = result.StatusCode ?? StatusCodes.Status200OK;

            if (result.Value is ValidationProblemDetails validation)
            {
                result.Value = ApiResponse.Fail(statusCode, "Validation failed.", validation.Errors);
            }
            else if (result.Value is ProblemDetails problem)
            {
                result.Value = ApiResponse.Fail(statusCode, problem.Title ?? "Request failed.");
            }
            else if (statusCode < 400)
            {
                result.Value = ApiResponse.Ok(result.Value!, statusCode);
            }

            // Serialise the wrapper, not the type the action originally declared
            result.DeclaredType = typeof(ApiResponse<System.Object>);
        }

        public void OnResultExecuted(ResultExecutedContext context) { }
    }
}