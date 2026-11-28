using Microsoft.AspNetCore.Mvc;
using ShootsNLadders.Core.Common;

namespace ShootsNLadders.Api.Extensions;

/// <summary>
/// Turns Core's <see cref="Error"/> into a standard ProblemDetails HTTP response (RFC 9457),
/// the same JSON shape ASP.NET Core already uses for validation errors.
/// </summary>
public static class ProblemExtensions
{
    /// <summary>
    /// Usage inside a controller: <c>return this.Problem(result.Error!);</c>
    /// </summary>
    public static ObjectResult Problem(this ControllerBase controller, Error error)
    {
        var (statusCode, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation failed"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error"),
        };

        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(
            controller.HttpContext,
            statusCode: statusCode,
            title: title,
            detail: error.Message);

        // Stable, machine-readable code (e.g. "entry.already_exists") for clients to check.
        problem.Extensions["code"] = error.Code;

        return new ObjectResult(problem) { StatusCode = statusCode };
    }
}
