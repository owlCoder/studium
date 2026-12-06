using Domain.Assignments;
using Domain.Results;
using Domain.Submissions;

namespace Infrastructure.Demo;

public static class SubmissionDemoData
{
    public static readonly Guid AssignmentId = Guid.Parse("12121212-0000-0000-0000-000000000001");
    public static readonly Guid StudentId = Guid.Parse("12121212-0000-0000-0000-000000000002");

    // ST-012: objavljen zadatak na ERS izvođenju za demonstraciju predaje i zamene.
    // Demo student DemoData.DemoStudentId je aktivan član tog izvođenja.
    public static readonly Guid PublishedAssignmentId = Guid.Parse("12121212-0000-0000-0000-000000000004");

    public static Result<Submission> CreateSubmission()
    {
        var attachment = Attachment.Create("primer.pdf", "application/pdf", 2048);
        if (!attachment.IsSuccess)
            return Result<Submission>.Failure(attachment.Error);

        return Submission.Create(Guid.NewGuid(), AssignmentId, StudentId, "Primer predaje individualnog rada.",
            new[] { attachment.Value },
            new DateTimeOffset(2026, 11, 23, 12, 0, 0, TimeSpan.FromHours(1)));
    }

    public static Result<Assignment> CreatePublishedAssignment()
    {
        var created = Assignment.CreateDraft(
            PublishedAssignmentId,
            DemoData.ErsId,
            "Demo individualni zadatak",
            "Zadatak za demonstraciju predaje i zamene rada.",
            "Predaj rad kao tekst ili prilog.",
            new DateTimeOffset(2027, 1, 31, 23, 59, 0, TimeSpan.FromHours(1)));

        if (!created.IsSuccess)
        {
            return created;
        }

        // Zadatak mora biti objavljen da bi student mogao da preda rad.
        string? publishError = created.Value.Publish();
        if (publishError != null)
        {
            return Result<Assignment>.Failure(new Error("DemoAssignmentNotPublished", publishError));
        }

        return created;
    }
}
