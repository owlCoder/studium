using Application.Contributions;
using Domain.Models;
using Infrastructure.Contributions;
using Infrastructure.Demo;

namespace ConsoleUi.Scenarios;

public static class St026UpdateDeleteScenario
{
    public static void Run()
    {
        var store = new InMemoryContributionReader();
        var phases = new InMemoryPhaseLockChecker(new[] { DemoContributions.PhaseTwo });
        var create = new CreateContributionHandler(
            store, InMemoryTeamMembershipReader.ForDemo(), phases);
        var review = new ContributionReviewHandler(store);
        var supplement = new SupplementContributionHandler(store, store, phases);
        var withdraw = new WithdrawContributionHandler(store, store, phases);

        var marko = DemoContributions.DemoStudentId;
        var teacher = new Viewer(DemoData.DemoTeacherId, ViewerRole.Teacher);

        var created = create.Handle(new CreateContributionCommand(
            marko, DemoContributions.TaskDisplay, DemoContributions.PhaseOne,
            "Radio sam na prikazu.", Array.Empty<EvidenceInput>()));

        if (created.IsFailure)
        {
            Console.WriteLine(CreateContributionErrorCodes.MessageFor(created.Error));
            return;
        }

        var id = created.Value;
        Console.WriteLine("Marko je podneo doprinos.");

        var returned = review.ReturnForSupplement(teacher, id, "Dodaj dokaz i konkretan opis.");
        Console.WriteLine(returned.Message);
        if (!returned.Success)
            return;

        var foreign = supplement.Handle(
            id, DemoContributions.OtherStudentId, "Tuđa dopuna", Array.Empty<Evidence>());
        Console.WriteLine($"Pokušaj drugog člana: {foreign.Error}");

        var updated = supplement.Handle(
            id, marko, "Napravio sam listu i detalje doprinosa.",
            new[] { new Evidence { Link = "https://example.com/dokaz" } });
        Console.WriteLine(updated.IsSuccess ? "Marko je dopunio doprinos." : updated.Error);
        if (updated.IsFailure)
            return;

        var withdrawn = withdraw.Handle(id, marko);
        Console.WriteLine(withdrawn.IsSuccess ? "Marko je povukao doprinos." : withdrawn.Error);
        if (withdrawn.IsFailure)
            return;

        var saved = store.GetById(id)!;
        foreach (var revision in saved.Revisions)
        {
            Console.WriteLine($"Verzija {revision.RevisionNumber}: {revision.Description}");

            if (!string.IsNullOrWhiteSpace(revision.ReviewerNote))
                Console.WriteLine($"Napomena nastavnika: {revision.ReviewerNote}");

            foreach (var evidence in revision.EvidenceItems)
                Console.WriteLine($"Dokaz: {evidence.Link}");
        }

        var locked = new Contribution(
            DemoContributions.TaskTests, marko, DemoContributions.PhaseTwo,
            "Raniji doprinos iz zaključane faze.", Array.Empty<Evidence>());
        store.Add(locked);

        var blocked = withdraw.Handle(locked.Id, marko);
        Console.WriteLine($"Pokušaj povlačenja: {blocked.Error}");
    }
}
