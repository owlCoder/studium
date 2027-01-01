using Application.Courses;

namespace ConsoleUi.Scenarios;

/// <summary>
/// Demonstracija ST-019: izbor grupa za prikaz nastavnog sadržaja nad sintetičkim grupama u memoriji.
/// Pokretanje: <c>dotnet run --project src/ConsoleUi -- --st-019</c>.
/// Scenario čita unos samo kada je izričito izabran; podrazumevani start ga ne pokreće.
/// Nije kompletan ST-019: nema trajnog čuvanja, stvarnih grupa izvođenja ni provere ovlašćenja.
/// </summary>
public static class St019GroupSelectionScenario
{
    public const string Argument = "--st-019";

    public static void Run(TextReader input, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        output.WriteLine("STUDIUM | ST-019: izbor grupa za prikaz nastavnog sadržaja (sintetički podaci u memoriji)");

        var mockGroups = new List<Guid> { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var selectedGroups = SelectGroupsForContent(mockGroups, input, output);

        if (selectedGroups.Count == 0)
        {
            output.WriteLine("Nije izabrana nijedna važeća grupa; sadržaju nije dodeljena publika.");
            return;
        }

        var service = new SelectContentGroupsService();
        var result = service.AssignGroupsToContent(Guid.NewGuid(), selectedGroups);
        output.WriteLine($"[USPEH] Dodeljeno {result.TargetGroupIds.Count} grupa nastavnom sadržaju.");
    }

    private static List<Guid> SelectGroupsForContent(List<Guid> availableGroupIds, TextReader input, TextWriter output)
    {
        for (int i = 0; i < availableGroupIds.Count; i++)
        {
            output.WriteLine($"[{i + 1}] Grupa ID: {availableGroupIds[i]}");
        }

        output.WriteLine();
        output.Write("Unesite redne brojeve grupa (odvojene zarezom, npr. 1, 2): ");

        // Kraj ulaza (null) tretira se kao prazan izbor, da scenario ne visi u skriptama.
        string line = input.ReadLine() ?? string.Empty;
        output.WriteLine();

        return line
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x.Trim(), out int val) ? val - 1 : -1)
            .Where(idx => idx >= 0 && idx < availableGroupIds.Count)
            .Select(idx => availableGroupIds[idx])
            .ToList();
    }
}
