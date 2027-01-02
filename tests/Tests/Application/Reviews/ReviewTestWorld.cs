using Application.Reviews;
using Application.Submissions;
using Infrastructure.Reviews;
using Infrastructure.Submissions;

namespace Tests.Application.Reviews;

/// <summary>
/// Sintetički svet za ST-014 testove: jedno izvođenje sa zadatkom i predajom studenta,
/// dva angažovana nastavnika, i drugo izvođenje sa svojim nastavnikom.
/// </summary>
internal sealed class ReviewTestWorld
{
    public Guid OfferingId { get; } = Guid.NewGuid();
    public Guid OtherOfferingId { get; } = Guid.NewGuid();
    public Guid TaskId { get; } = Guid.NewGuid();
    public Guid SubmissionId { get; } = Guid.NewGuid();
    public Guid StudentId { get; } = Guid.NewGuid();
    public Guid TeacherId { get; } = Guid.NewGuid();
    public Guid SecondTeacherId { get; } = Guid.NewGuid();
    public Guid OtherOfferingTeacherId { get; } = Guid.NewGuid();

    public InMemorySubmissionReviewStore Store { get; } = new();
    public InMemoryReviewRepository Repository { get; } = new();
    public ReviewAccessGuard Guard { get; }

    public ReviewTestWorld()
    {
        Store.AddTask(new ReviewTask(TaskId, OfferingId, "Zadatak"));
        Store.AddSubmission(new SubmittedWork(SubmissionId, TaskId, StudentId, "https://example.test/rad", DateTimeOffset.UtcNow));
        Store.AddStaff(TeacherId, OfferingId);
        Store.AddStaff(SecondTeacherId, OfferingId);
        Store.AddStaff(OtherOfferingTeacherId, OtherOfferingId);
        Guard = new ReviewAccessGuard(Store, Store, Store);
    }

    /// <summary>Dodaje još jednu predaju na isti zadatak.</summary>
    public Guid AddSubmission()
    {
        var id = Guid.NewGuid();
        Store.AddSubmission(new SubmittedWork(id, TaskId, Guid.NewGuid(), "https://example.test/rad-2", DateTimeOffset.UtcNow));
        return id;
    }

    public SaveReviewDraftHandler SaveHandler() => new(Repository, Guard);
    public PublishReviewHandler PublishHandler() => new(Repository, Guard);
    public GetPublishedReviewHandler GetHandler() => new(Repository, Guard);
}
