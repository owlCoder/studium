using Application.Submissions;
using Domain;
using Infrastructure.Submissions;

namespace Infrastructure.Demo;

/// <summary>Sintetički primer iz specifikacije ST-013: 10 studenata, 7 predaja, 4 pregledane.</summary>
public static class SubmissionReviewDemo
{
    public static readonly Guid TaskId = Guid.Parse("13000000-0000-0000-0000-000000000001");
    public static readonly Guid OfferingId = Guid.Parse("13000000-0000-0000-0000-000000000002");
    public static readonly Guid StaffId = Guid.Parse("13000000-0000-0000-0000-000000000003");

    public static InMemorySubmissionReviewStore CreateStore()
    {
        var store = new InMemorySubmissionReviewStore();
        store.AddTask(new ReviewTask(TaskId, OfferingId, "Demo zadatak"));
        store.AddStaff(StaffId, OfferingId);

        for (var i = 1; i <= 10; i++)
        {
            var studentId = Guid.NewGuid();
            store.AddStudent(OfferingId, new MemberContract(studentId, $"Student {i}", "Student"));
            if (i > 7)
                continue;

            var submissionId = Guid.NewGuid();
            store.AddSubmission(new SubmittedWork(submissionId, TaskId, studentId,
                $"https://example.test/rad-{i}",
                new DateTimeOffset(2026, 12, 1, 20, i, 0, TimeSpan.Zero)));
            if (i <= 4)
                store.SetStatus(submissionId,
                    i == 4 ? SubmissionStatus.NeedsRevision : SubmissionStatus.Accepted);
        }

        return store;
    }

    public static SubmissionOverviewService CreateService(InMemorySubmissionReviewStore store) =>
        new(store, store, store, store, store);
}
