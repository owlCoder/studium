using Application.Contributions;
using Infrastructure.Contributions;
using Infrastructure.Demo;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-026 (pregled doprinosa) nad demo podacima u memoriji.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-026</c>.
/// Konzola nema prijavu: ko gleda zadaje se ručno, ali se <see cref="Viewer"/> pravi istim
/// <see cref="ViewerResolver"/>-om kao u Api-ju (angažovanja iz ST-007 demo podataka).
/// </summary>
public static class St026Scenario
{
    public static async Task RunAsync()
    {
        var queries = new ContributionQueries(DemoContributions.Create(), DemoContributions.CreateOfferingReader());
        var viewers = new ViewerResolver(DemoData.CreateStaffOfferingsReader());

        // Student: samo sopstveni doprinosi.
        Console.WriteLine("STUDIUM | ST-026: Pregled doprinosa (demo student)");
        var student = await viewers.ResolveAsync(DemoData.DemoStudentId);
        var own = queries.List(student);
        ContributionPrinter.PrintList(own, Console.Out);

        // Detalji doprinosa sa najviše verzija (pokazuje istoriju dopuna).
        ContributionDetailsDto? chosen = null;
        foreach (var item in own)
        {
            if (queries.TryGetDetails(student, item.Id, out var details, out _) && details is not null &&
                (chosen is null || details.History.Count > chosen.History.Count))
                chosen = details;
        }

        if (chosen is not null)
        {
            Console.WriteLine();
            ContributionPrinter.PrintDetails(chosen, Console.Out);
        }

        // Nastavnik: doprinosi izvođenja na kojima je angažovan (ERS i OIB).
        Console.WriteLine();
        Console.WriteLine("Demo nastavnik (angažovan na ERS i OIB):");
        var teacher = await viewers.ResolveAsync(DemoData.DemoTeacherId);
        ContributionPrinter.PrintList(queries.List(teacher), Console.Out);

        // Asistentkinja: angažovana samo na OIB, pa vidi samo doprinose tog izvođenja.
        Console.WriteLine();
        Console.WriteLine("Demo asistentkinja (angažovana samo na OIB):");
        var assistant = await viewers.ResolveAsync(DemoData.DemoAssistantId);
        ContributionPrinter.PrintList(queries.List(assistant), Console.Out);
    }
}
