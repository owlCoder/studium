namespace Application.Staff;

public enum StaffErrorCode
{
    InvalidInput,
    AccessDenied,
    NotFound,
    BusinessRule
}

/// <summary>Rezultat operacije bez vrednosti: uspeh ili greška sa porukom (bez izuzetaka).</summary>
public class StaffResult
{
    protected StaffResult(bool isSuccess, StaffErrorCode? errorCode, string message)
    {
        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        Message = message;
    }

    public bool IsSuccess { get; }
    public StaffErrorCode? ErrorCode { get; }
    public string Message { get; }

    public static StaffResult Success() => new(true, null, string.Empty);

    public static StaffResult Failure(StaffErrorCode code, string message) => new(false, code, message);
}

/// <summary>Rezultat operacije sa vrednošću.</summary>
public sealed class StaffResult<T> : StaffResult
{
    private StaffResult(bool isSuccess, T? value, StaffErrorCode? errorCode, string message)
        : base(isSuccess, errorCode, message)
    {
        Value = value;
    }

    public T? Value { get; }

    public static StaffResult<T> Success(T value) => new(true, value, null, string.Empty);

    public new static StaffResult<T> Failure(StaffErrorCode code, string message) =>
        new(false, default, code, message);
}
