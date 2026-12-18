using Domain.Academic;

namespace Application.Academic;

/// <summary>Tekstualni prikaz pregleda godine (za konzolu i demo). Čista funkcija, lako se testira.</summary>
public static class AcademicYearOverviewText
{
    public const string ArchivedMark = "ARHIVIRANO";

    public static IReadOnlyList<string> Format(AcademicYearOverview overview)
    {
        var lines = new List<string>
        {
            $"Akademska godina {overview.Label}: {overview.StartsAt:dd.MM.yyyy.} - {overview.EndsAt:dd.MM.yyyy.}"
        };

        if (overview.Offerings.Count == 0)
        {
            lines.Add($"Za godinu {overview.Label} nema izvođenja.");
            return lines;
        }

        foreach (var item in overview.Offerings)
        {
            var archived = item.IsArchived ? $" | {ArchivedMark}" : string.Empty;
            lines.Add(
                $"  {item.CourseCode} {item.CourseName} | {StateName(item.State)} | Odgovorni: {item.ResponsibleTeacher}{archived}");
        }

        return lines;
    }

    public static string StateName(OfferingState state) => state switch
    {
        OfferingState.InPreparation => "U pripremi",
        OfferingState.Active => "Aktivno",
        OfferingState.Completed => "Završeno",
        _ => "Nepoznato"
    };
}
