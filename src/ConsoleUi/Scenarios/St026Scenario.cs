using Application.Contributions;
using Infrastructure.Contributions;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-026 (pregled doprinosa) nad demo podacima u memoriji.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-026</c>.
/// </summary>
public static class St026Scenario
{
    public static void Run()
    {
        Console.WriteLine("STUDIUM | ST-026: Pregled doprinosa (demo student)");

        var queries = new ContributionQueries(DemoContributions.Create());
        var viewer = new Viewer(DemoContributions.DemoStudentId, ViewerRole.Student);

        var own = queries.List(viewer);
        ContributionPrinter.PrintList(own, Console.Out);

        // Detalji doprinosa sa najviše verzija (pokazuje istoriju dopuna).
        ContributionDetailsDto? chosen = null;
        foreach (var item in own)
        {
            if (queries.TryGetDetails(viewer, item.Id, out var details, out _) && details is not null &&
                (chosen is null || details.History.Count > chosen.History.Count))
                chosen = details;
        }

        if (chosen is not null)
        {
            Console.WriteLine();
            ContributionPrinter.PrintDetails(chosen, Console.Out);
        }
    }
}
