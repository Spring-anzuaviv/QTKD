using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

/// <summary>
/// Mẫu phản hồi thống nhất:
/// - Thành công: 200/201 + JSON của resource.
/// - Lỗi: ProblemDetails (RFC 7807) kèm "code"; riêng 400 dùng ValidationProblemDetails với "errors" theo trường.
/// </summary>
public static class ApiControllerExtensions
{
    public const string UserHeader = "X-User-Id";
    public const string IdempotencyHeader = "Idempotency-Key";

    public static IActionResult ToErrorResult(this ControllerBase c, ServiceError error)
    {
        if (error.Kind == ErrorKind.Validation)
        {
            var vpd = new ValidationProblemDetails(error.Fields!.ToDictionary(k => k.Key, k => k.Value))
            {
                Title = error.Message,
                Status = StatusCodes.Status400BadRequest
            };
            vpd.Extensions["code"] = error.Code;
            return new ObjectResult(vpd) { StatusCode = StatusCodes.Status400BadRequest };
        }

        var (status, title) = error.Kind switch
        {
            ErrorKind.NotFound => (StatusCodes.Status404NotFound, "Not found"),
            ErrorKind.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorKind.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorKind.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _ => (StatusCodes.Status500InternalServerError, "Error")
        };
        var pd = new ProblemDetails { Title = title, Status = status, Detail = error.Message };
        pd.Extensions["code"] = error.Code;
        return new ObjectResult(pd) { StatusCode = status };
    }

    public static IActionResult ToResult<T>(this ControllerBase c, Result<T> result, Func<T, IActionResult> onSuccess)
        => result.IsSuccess ? onSuccess(result.Value!) : c.ToErrorResult(result.Error!);

    public static string? UserId(this ControllerBase c)
        => c.Request.Headers[UserHeader].FirstOrDefault();

    public static IActionResult NotFoundProblem(this ControllerBase c, string title, string detail, string code)
        => c.ToErrorResult(new ServiceError(ErrorKind.NotFound, code, detail));
}
