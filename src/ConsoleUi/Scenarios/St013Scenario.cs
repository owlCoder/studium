using System.Globalization;
using Application.Submissions;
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
        var result = await service.GetTaskSubmissionReviewAsync(
            SubmissionReviewDemo.TaskId, SubmissionReviewDemo.StaffId);

        if (!result.IsSuccess)
        {
            Console.WriteLine(result.Error.Message);
            return;
        }

        var lists = result.Value;
        var counts = await service.GetStatusCountsForTaskAsync(
            SubmissionReviewDemo.TaskId, SubmissionReviewDemo.StaffId);

        Console.WriteLine($"Bez predaje: {counts.WithoutSubmissionCount}");
        foreach (var entry in lists.WithoutSubmission)
            Console.WriteLine($"  {entry.Student.FullName} | nema predaje | bez predaje");

        Console.WriteLine($"Nepregledano: {counts.UnreviewedCount}");
        foreach (var entry in lists.Unreviewed)
            Console.WriteLine($"  {Row(entry)} | nepregledano | {entry.ValidSubmission!.ContentUrl}");

        Console.WriteLine($"Pregledano: {counts.ReviewedCount}");
        foreach (var entry in lists.Reviewed)
            Console.WriteLine($"  {Row(entry)} | pregledano ({entry.ValidSubmission!.Status})");
    }

    // Student i vreme važeće predaje (UTC, jer demo podaci nemaju vremensku zonu korisnika).
    private static string Row(SubmissionReviewEntry entry) =>
        $"{entry.Student.FullName} | predato {entry.ValidSubmission!.SubmittedAt.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture)} UTC";
}
