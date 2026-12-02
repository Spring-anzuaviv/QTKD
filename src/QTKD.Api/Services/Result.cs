namespace QTKD.Api.Services;

public enum ErrorKind { NotFound, Validation, Conflict, Forbidden, Unauthorized }

/// <param name="Code">Mã lỗi máy đọc được, để UI/test đối chiếu (vd: CONTRACT_NOT_EDITABLE).</param>
/// <param name="Fields">Chi tiết lỗi theo trường (chỉ với Validation).</param>
public record ServiceError(ErrorKind Kind, string Code, string Message, IReadOnlyDictionary<string, string[]>? Fields = null);

public class Result<T>
{
    public T? Value { get; private init; }
    public ServiceError? Error { get; private init; }
    public bool IsSuccess => Error is null;

    public static Result<T> Ok(T value) => new() { Value = value };
    public static Result<T> Fail(ServiceError error) => new() { Error = error };
    public static Result<T> Fail(ErrorKind kind, string code, string message) => Fail(new ServiceError(kind, code, message));
    public static Result<T> Invalid(string code, string message, IReadOnlyDictionary<string, string[]> fields)
        => Fail(new ServiceError(ErrorKind.Validation, code, message, fields));
}
