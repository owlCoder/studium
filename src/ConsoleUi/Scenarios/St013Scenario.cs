using Infrastructure.Demo;

namespace ConsoleUi.Scenarios;

// ST-013: servis pregleda predaja nad sintetičkim podacima u memoriji.
// Pokretanje: dotnet run --project src/ConsoleUi -- st-013
public static class St013Scenario
{
    public static async Task RunAsync()
    {
        Console.WriteLine("STUDIUM | ST-013: pregled pristiglih radova (sintetički podaci u memoriji)");

        var service = SubmissionReviewDemo.CreateService(SubmissionReviewDemo.CreateStore());
        var lists = await service.GetTaskSubmissionReviewAsync(
            SubmissionReviewDemo.TaskId, SubmissionReviewDemo.StaffId);
        var counts = await service.GetStatusCountsForTaskAsync(
            SubmissionReviewDemo.TaskId, SubmissionReviewDemo.StaffId);

        Console.WriteLine($"Bez predaje: {counts.WithoutSubmissionCount}");
        foreach (var entry in lists.WithoutSubmission)
            Console.WriteLine($"  {entry.Student.FullName}");

        Console.WriteLine($"Nepregledano: {counts.UnreviewedCount}");
        foreach (var entry in lists.Unreviewed)
            Console.WriteLine($"  {entry.Student.FullName} - {entry.ValidSubmission!.ContentUrl}");

        Console.WriteLine($"Pregledano: {counts.ReviewedCount}");
        foreach (var entry in lists.Reviewed)
            Console.WriteLine($"  {entry.Student.FullName} - {entry.ValidSubmission!.Status}");
    }
}
