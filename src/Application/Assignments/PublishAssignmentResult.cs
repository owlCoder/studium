namespace Application.Assignments;

public sealed record PublishAssignmentResult(bool IsSuccess, string? Error)
{
    public bool IsUnavailable { get; init; }

    public static PublishAssignmentResult Success() => new(true, null);

    public static PublishAssignmentResult Failure(string error) => new(false, error);

    public static PublishAssignmentResult Unavailable(string error) =>
        new(false, error) { IsUnavailable = true };
}
