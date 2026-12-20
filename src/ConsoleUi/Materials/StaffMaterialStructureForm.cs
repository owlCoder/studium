using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz strukture fascikli i materijala za nastavnika (ST-010, US-04).
/// Fascikle su na početku zatvorene; unos rednog broja otvara ili zatvara fasciklu.
/// Uz materijal stoji oznaka stanja (nacrt, objavljen, povučen).
/// Prazna struktura i greška pri učitavanju imaju različite poruke.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo proverava
/// <see cref="GetMaterialStructureForStaffHandler"/>.
/// </summary>
public sealed class StaffMaterialStructureForm
{
    public const string EmptyStateMessage = "  (nema fascikli ni materijala)";

    private readonly GetMaterialStructureForStaffHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public StaffMaterialStructureForm(
        GetMaterialStructureForStaffHandler handler,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Prikazuje strukturu dok korisnik ne unese prazan red. Vraća rezultat handlera:
    /// prazna struktura je uspeh, a kod neuspeha se ispisuje razlog.
    /// </summary>
    public async Task<MaterialResult<MaterialFolderNode>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var result = await _handler.HandleAsync(
            new GetMaterialStructureForStaffQuery(requestingUserId, courseOfferingId),
            cancellationToken);

        if (result.IsFailure)
        {
            _output.WriteLine($"Struktura materijala nije dostupna: {result.Error.Message}");
            return result;
        }

        if (result.Value.IsEmpty)
        {
            _output.WriteLine("Struktura materijala:");
            _output.WriteLine(EmptyStateMessage);
            return result;
        }

        Browse(result.Value);
        return result;
    }

    private void Browse(MaterialFolderNode root)
    {
        var openFolders = new HashSet<Guid>();

        while (true)
        {
            // Redni brojevi važe samo za fascikle koje su trenutno na ekranu.
            var shownFolders = new List<Guid>();
            _output.WriteLine("Struktura materijala:");
            WriteContent(root, "  ", openFolders, shownFolders);

            if (shownFolders.Count == 0)
                return;

            _output.Write("Redni broj fascikle za otvaranje ili zatvaranje (Enter = kraj): ");
            var choice = _input.ReadLine();
            if (string.IsNullOrWhiteSpace(choice))
                return;

            if (!int.TryParse(choice.Trim(), out var number) || number < 1 || number > shownFolders.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            var selected = shownFolders[number - 1];
            if (!openFolders.Remove(selected))
                openFolders.Add(selected);
        }
    }

    private void WriteContent(
        MaterialFolderNode node,
        string indent,
        HashSet<Guid> openFolders,
        List<Guid> shownFolders)
    {
        foreach (var folder in node.Folders)
        {
            var isOpen = openFolders.Contains(folder.Id);
            shownFolders.Add(folder.Id);
            _output.WriteLine($"{indent}{shownFolders.Count}. [{(isOpen ? '-' : '+')}] {folder.Name}");

            if (!isOpen)
                continue;

            if (folder.IsEmpty)
                _output.WriteLine($"{indent}    (prazna fascikla)");

            WriteContent(folder, indent + "    ", openFolders, shownFolders);
        }

        foreach (var material in node.Materials)
        {
            _output.WriteLine(
                $"{indent}- {material.Name} — {StaffMaterialListForm.StateLabel(material.PublicationState)}");
        }
    }
}
