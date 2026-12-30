using KinAikya.Application.Common;

namespace KinAikya.Api.Http;

/// <summary>The single place where a use-case Result becomes an HTTP response.</summary>
public static class ResultHttpExtensions
{
    public static IResult ToHttp<T>(this Result<T> result, int successStatusCode = StatusCodes.Status200OK) =>
        result.Status switch
        {
            ResultStatus.Ok => Results.Json(result.Value, statusCode: successStatusCode),
            // Same shape as the 400s from ValidationFilter: ValidationProblem with a field-level errors map.
            ResultStatus.Invalid => Results.ValidationProblem(result.Errors),
            ResultStatus.Conflict => Results.Problem(statusCode: StatusCodes.Status409Conflict, detail: result.Error),
            _ => throw new InvalidOperationException($"Unmapped result status {result.Status}."),
        };
}
