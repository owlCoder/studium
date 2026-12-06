using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Contributions;
using Infrastructure.Contributions;
using Infrastructure.Demo;

namespace ConsoleUi.Scenarios;

public static class St026CreateScenario
{
    public static async Task RunAsync()
    {
        InMemoryContributionReader store = DemoContributions.Create();

        ICreateContributionHandler create = new CreateContributionHandler(
            store,
            InMemoryTeamMembershipReader.ForDemo(),
            new AllPhasesOpen());

        Console.WriteLine("STUDIUM | ST-026: Evidentiranje doprinosa (demo student, zaduženje „Pretraga predmeta”, faza 2)");
        var menu = new CreateContributionMenu(create, Console.In, Console.Out);
        var result = menu.Run(DemoContributions.DemoStudentId,
                              DemoContributions.TaskSearchCourses,
                              DemoContributions.PhaseTwo);

        if (result.IsFailure)
            return;

        IContributionReadService reading = new ContributionReadService(store, DemoContributions.CreateOfferingReader());
        var viewer = await new ViewerResolver(DemoData.CreateStaffOfferingsReader())
            .ResolveAsync(DemoContributions.DemoStudentId);

        Console.WriteLine();
        Console.WriteLine("Moji doprinosi posle unosa:");
        var list = reading.List(viewer);
        if (list.IsSuccess)
            ContributionPrinter.PrintList(list.Value!, Console.Out);
    }

    /// <summary>
    /// PRIVREMENO: dok ne stigne prava implementacija <see cref="IPhaseLockChecker"/> (Delete deo ST-026),
    /// u demo scenariju nijedna faza nije zaključana.
    /// </summary>
    private sealed class AllPhasesOpen : IPhaseLockChecker
    {
        public bool IsLocked(Guid phaseId) => false;
    }
}

