using Application.Access;
using Application.Search;
using Domain.Assignments;
using Domain.Search;
using Infrastructure.Demo;

namespace Infrastructure.Search;

/// <summary>
/// Demo zadaci i materijali za pretragu (ST-018, KT2 US-16), na istim izvođenjima kao
/// <see cref="DemoData"/>. Uz Janina demo obaveštenja (<see cref="SearchDemoData"/>) daje primer
/// iz specifikacije: nastavnik koji traži "kolokvijum" vidi i nacrt, a student ne.
/// </summary>
public static class SearchDemoCatalog
{
    public static readonly Guid ErsHomeworkId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    public static readonly Guid ErsKolokvijumDraftTaskId = Guid.Parse("b0000000-0000-0000-0000-000000000002");
    public static readonly Guid ErsKolokvijumMaterialId = Guid.Parse("b0000000-0000-0000-0000-000000000003");
    public static readonly Guid OibMaterialId = Guid.Parse("b0000000-0000-0000-0000-000000000004");

    public static IReadOnlyList<Assignment> CreateAssignments()
    {
        var homework = Assignment.CreateDraft(
            ErsHomeworkId,
            DemoData.ErsId,
            "Domaći zadatak 1",
            "Projektovanje po SOLID principima",
            "Predati ZIP sa rešenjem",
            new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero)).Value!;
        // Publish vraća razlog ako objava ne uspe; tada se zadatak ne nudi kao objavljen.
        var publishError = homework.Publish();

        var kolokvijumDraft = Assignment.CreateDraft(
            ErsKolokvijumDraftTaskId,
            DemoData.ErsId,
            "Kolokvijum - zadaci za vežbu",
            "Nacrt: zadaci se još pripremaju",
            null,
            null).Value!;

        return publishError is null
            ? new[] { homework, kolokvijumDraft }
            : new[] { kolokvijumDraft };
    }

    public static IReadOnlyList<SearchableItem> CreateMaterials()
    {
        return new[]
        {
            new SearchableItem(
                ErsKolokvijumMaterialId,
                ContentType.Material,
                DemoData.ErsId,
                "Kolokvijum - primeri rešenja",
                "Rešeni zadaci sa prošlogodišnjeg kolokvijuma",
                ContentState.Published),
            new SearchableItem(
                OibMaterialId,
                ContentType.Material,
                DemoData.OibId,
                "Predavanje 3 - kriptografija",
                "Simetrični i asimetrični algoritmi",
                ContentState.Published)
        };
    }
}
