using Application.Submissions;
using Domain;
using Infrastructure.Submissions;

namespace Infrastructure.Demo;

/// <summary>
/// Sintetički primer iz specifikacije ST-013: 10 studenata, 7 predaja, 4 pregledane.
/// ID-jevi su stalni, da bi isti zahtevi (konzola, API, testovi) uvek davali isti ispis.
/// </summary>
public static class SubmissionReviewDemo
{
    public static readonly Guid TaskId = Guid.Parse("13000000-0000-0000-0000-000000000001");
    public static readonly Guid OfferingId = Guid.Parse("13000000-0000-0000-0000-000000000002");
    public static readonly Guid StaffId = Guid.Parse("13000000-0000-0000-0000-000000000003");

    /// <summary>Student i (pa) predaja broj <paramref name="i"/>, 1–10; predaju imaju studenti 1–7.</summary>
    public static Guid StudentId(int i) => Guid.Parse($"13000000-0000-0000-0001-{i:D12}");
    public static Guid SubmissionId(int i) => Guid.Parse($"13000000-0000-0000-0002-{i:D12}");

    /// <summary>Konzolni demo: sopstveno izvođenje i nastavnik upisan direktno u skladište.</summary>
    public static InMemorySubmissionReviewStore CreateStore()
    {
        var store = new InMemorySubmissionReviewStore();
        Seed(store, OfferingId);
        store.AddStaff(StaffId, OfferingId);
        return store;
    }

    /// <summary>
    /// Upisuje zadatak, 10 studenata i 7 predaja na zadato izvođenje. Angažovanje se ne upisuje:
    /// u API-ju ga daje evidencija angažovanja (EngagementStaffAccessChecker).
    /// </summary>
    public static void Seed(InMemorySubmissionReviewStore store, Guid offeringId)
    {
        ArgumentNullException.ThrowIfNull(store);

        store.AddTask(new ReviewTask(TaskId, offeringId, "Demo zadatak"));

        for (var i = 1; i <= 10; i++)
        {
            var studentId = StudentId(i);
            store.AddStudent(offeringId, new MemberContract(studentId, $"Student {i}", "Student"));
            if (i > 7)
                continue;

            var submissionId = SubmissionId(i);
            store.AddSubmission(new SubmittedWork(submissionId, TaskId, studentId,
                $"https://example.test/rad-{i}",
                new DateTimeOffset(2026, 12, 1, 20, i, 0, TimeSpan.Zero)));
            if (i <= 4)
                store.SetStatus(submissionId,
                    i == 4 ? SubmissionStatus.NeedsRevision : SubmissionStatus.Accepted);
        }
    }

    public static SubmissionOverviewService CreateService(InMemorySubmissionReviewStore store) =>
        new(store, store, store, store, store);
}
