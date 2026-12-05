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
        Console.WriteLine("STUDIUM | ST-026: Pregled doprinosa (student 10)");

        var queries = new ContributionQueries(DemoContributions.Create());
        var viewer = new Viewer(10, ViewerRole.Student);

        ContributionPrinter.PrintList(queries.List(viewer), Console.Out);

        Console.WriteLine();
        if (queries.TryGetDetails(viewer, 3, out var details, out var error))
            ContributionPrinter.PrintDetails(details!, Console.Out);
        else
            Console.WriteLine(error);
    }
}
