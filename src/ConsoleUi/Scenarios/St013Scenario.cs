using Infrastructure;

namespace ConsoleUi.Scenarios;

// ST-013: demonstracija brojača stanja predaja nad mock podacima.
// Pokretanje: dotnet run --project src/ConsoleUi -- st-013
public static class St013Scenario
{
    public static async Task RunAsync()
    {
        Console.WriteLine("STUDIUM | Demonstracija brojača stanja predaja (ST-013, mock podaci)");

        var overview = new MockSubmissionOverviewService();
        var counts = await overview.GetStatusCountsForTaskAsync(overview.DefaultTaskId, overview.DefaultMemberId);
        var submissions = await overview.GetSubmissionsForTaskAsync(overview.DefaultTaskId, overview.DefaultMemberId);

        Console.WriteLine($"Bez predaje:   {counts.WithoutSubmissionCount}");
        Console.WriteLine($"Nepregledano:  {counts.UnreviewedCount}");
        Console.WriteLine($"Pregledano:    {counts.ReviewedCount}");
        Console.WriteLine("Važeće predaje:");
        foreach (var s in submissions)
            Console.WriteLine($"  {s.MemberName} - {s.Status} - {s.ContentUrl}");
    }
}
