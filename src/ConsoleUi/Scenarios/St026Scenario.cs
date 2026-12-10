using Application.Contributions;
using Infrastructure.Contributions;
using Infrastructure.Demo;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-026 (pregled doprinosa) nad demo podacima u memoriji.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- st-026</c>.
/// Konzola nema prijavu: ko gleda zadaje se ručno, ali se <see cref="ContributionViewer"/> pravi istim
/// <see cref="ViewerResolver"/>-om kao u Api-ju (angažovanja iz ST-007 demo podataka).
/// Ovo je i composition root za konzolu: jedino ovde se biraju konkretne klase.
/// </summary>
public static class St026Scenario
{
    public static async Task RunAsync()
    {
        IContributionReadService reading =
            new ContributionReadService(DemoContributions.Create(), DemoContributions.CreateOfferingReader());
        var viewers = new ViewerResolver(DemoData.CreateStaffOfferingsReader());

        // Student: samo sopstveni doprinosi.
        Console.WriteLine("STUDIUM | ST-026: Pregled doprinosa (demo student)");
        var student = await viewers.ResolveAsync(DemoData.DemoStudentId);
        var own = reading.List(student);
        if (own.IsFailure)
        {
            Console.WriteLine(ContributionErrorCodes.MessageFor(own.Error));
            return;
        }

        ContributionPrinter.PrintList(own.Value!, Console.Out);

        // Detalji doprinosa sa najviše verzija (pokazuje istoriju dopuna).
        ContributionDetailsDto? chosen = null;
        foreach (var item in own.Value!)
        {
            var details = reading.GetDetails(student, item.Id);
            if (details.IsSuccess && (chosen is null || details.Value!.History.Count > chosen.History.Count))
                chosen = details.Value;
        }

        if (chosen is not null)
        {
            Console.WriteLine();
            ContributionPrinter.PrintDetails(chosen, Console.Out);
        }

        // Nastavnik: doprinosi izvođenja na kojima je angažovan (ERS i OIB).
        Console.WriteLine();
        Console.WriteLine("Demo nastavnik (angažovan na ERS i OIB):");
        await PrintListFor(reading, viewers, DemoData.DemoTeacherId);

        // Asistentkinja: angažovana samo na OIB, pa vidi samo doprinose tog izvođenja.
        Console.WriteLine();
        Console.WriteLine("Demo asistentkinja (angažovana samo na OIB):");
        await PrintListFor(reading, viewers, DemoData.DemoAssistantId);
    }

    private static async Task PrintListFor(IContributionReadService reading, ViewerResolver viewers, Guid userId)
    {
        var viewer = await viewers.ResolveAsync(userId);
        var list = reading.List(viewer);
        if (list.IsFailure)
        {
            Console.WriteLine(ContributionErrorCodes.MessageFor(list.Error));
            return;
        }

        ContributionPrinter.PrintList(list.Value!, Console.Out);
    }
}
