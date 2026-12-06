using Application.Access;
using Application.Identity;

namespace Application.Submissions;

public sealed record OpenedSubmissionDto(
    Guid SubmissionId,
    Guid TaskId,
    Guid StudentId,
    string ContentUrl,
    DateTimeOffset SubmittedAt);

public sealed class OpenSubmissionContentHandler
{
    private readonly ResolveSessionUserHandler _sessionResolver;
    private readonly ISubmittedWorkReader _submissions;
    private readonly IReviewTaskReader _tasks;
    private readonly SubmissionAccessPolicy _accessPolicy;

    public OpenSubmissionContentHandler(
        ResolveSessionUserHandler sessionResolver,
        ISubmittedWorkReader submissions,
        IReviewTaskReader tasks,
        SubmissionAccessPolicy accessPolicy)
    {
        _sessionResolver = sessionResolver ?? throw new ArgumentNullException(nameof(sessionResolver));
        _submissions = submissions ?? throw new ArgumentNullException(nameof(submissions));
        _tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
        _accessPolicy = accessPolicy ?? throw new ArgumentNullException(nameof(accessPolicy));
    }

    public async Task<OpenedSubmissionDto?> HandleAsync(
        string sessionToken,
        UserRole role,
        Guid submissionId,
        CancellationToken cancellationToken = default)
    {
        var session = await _sessionResolver.HandleAsync(sessionToken, cancellationToken);
        if (!session.IsSuccess || session.Value == Guid.Empty)
            throw new UnauthorizedAccessException("Pristup odbijen: Nevažeća sesija.");

        var work = await _submissions.FindAsync(submissionId);
        if (work is null)
            return null;

        var task = await _tasks.FindAsync(work.TaskId)
            ?? throw new KeyNotFoundException("Zadatak nije pronađen.");

        var currentUser = new UserContext(session.Value, role);
        await _accessPolicy.EnsureCanOpenSubmissionAsync(
            currentUser,
            work.StudentId,
            task.OfferingId,
            cancellationToken);

        return new OpenedSubmissionDto(
            work.SubmissionId,
            work.TaskId,
            work.StudentId,
            work.ContentUrl,
            work.SubmittedAt);
    }
}