namespace Application.Assignments;

public sealed record ReopenAssignmentResult(
    bool IsSuccess,
    string? Error,
    ReopenAssignmentErrorKind? ErrorKind = null)
{
    public static ReopenAssignmentResult Success() => new(true, null, null);

    public static ReopenAssignmentResult Failure(string error, ReopenAssignmentErrorKind errorKind) =>
        new(false, error, errorKind);
}
