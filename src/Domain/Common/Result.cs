
namespace Domain.Common;

public static class CourseErrorCodes
{
    public const string CourseNotFound = "CourseNotFound";
    public const string DuplicateCourseCode = "DuplicateCourseCode";
    public const string CourseCodeLocked = "CourseCodeLocked";
    public const string InvalidCourseData = "InvalidCourseData";
}

public class Result
{
    protected Result(bool isSuccess, string error, string errorCode)
    {
        IsSuccess = isSuccess;
        Error = error;
        ErrorCode = errorCode;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string Error { get; }
    public string ErrorCode { get; }

    public static Result Success() => new(true, string.Empty, string.Empty);
    public static Result Failure(string error) => new(false, error, string.Empty);
    public static Result Failure(string error, string errorCode) => new(false, error, errorCode);
}

public sealed class Result<T> : Result
{
    private Result(bool isSuccess, T? value, string error, string errorCode) : base(isSuccess, error, errorCode)
    {
        Value = value;
    }

    public T? Value { get; }

    public static Result<T> Success(T value) => new(true, value, string.Empty, string.Empty);
    public static new Result<T> Failure(string error) => new(false, default, error, string.Empty);

    /// <summary>Neuspeh koji nosi rezervnu vrednost umesto null.</summary>
    public static Result<T> Failure(string error, T fallback) => new(false, fallback, error, string.Empty);
    public static Result<T> FailureWithFallback(string error, T fallback, string errorCode = "") => new(false, fallback, error, errorCode);
    public static new Result<T> Failure(string error, string errorCode) => new(false, default, error, errorCode);
}
