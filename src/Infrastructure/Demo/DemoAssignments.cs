using Application.Assignments;
using Domain.Assignments;

namespace Infrastructure.Demo;

public static class DemoAssignments
{
    public static async Task SeedAsync(IAssignmentRepository repository, TimeProvider time)
    {
        var now = time.GetUtcNow();
        var published = Assignment.CreateDraft(DemoActivities.PublishedAssignmentId, DemoActivities.ErsOfferingId,
            "Modeliranje slučaja upotrebe", "Opišite tok izabranog slučaja upotrebe.",
            "Priložite dijagram i opišite osnovni i alternativni tok.", now.AddDays(7));
        published.Publish();

        var closed = Assignment.CreateDraft(Guid.Parse("66666666-0000-0000-0000-000000000003"),
            DemoActivities.ErsOfferingId, "Analiza zahteva", "Analizirajte zahteve iz specifikacije.",
            "Izdvojite funkcionalne zahteve i navedite kriterijume prihvatanja.", now.AddDays(-7));
        closed.Publish();
        closed.Close();

        var draft = Assignment.CreateDraft(DemoActivities.DraftAssignmentId, DemoActivities.ErsOfferingId,
            "Priprema projekta", null, null, null);

        await repository.SaveAsync(published);
        await repository.SaveAsync(closed);
        await repository.SaveAsync(draft);
    }
}
