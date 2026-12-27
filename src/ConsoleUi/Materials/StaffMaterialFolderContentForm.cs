using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz sadržaja jedne fascikle za nastavnika, sa putanjom iznad sadržaja (ST-010, US-12).
/// Pregled počinje u korenu izvođenja, a unos rednog broja otvara podfasciklu,
/// a „p” i broj dela putanje vraća u tu fasciklu ili u koren.
/// Za razliku od <see cref="StaffMaterialStructureForm"/>, koja prikazuje celo stablo, ovde se vidi
/// samo trenutna fascikla. Prazna fascikla i greška pri učitavanju imaju različite poruke.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo proverava
/// <see cref="GetMaterialStructureForStaffHandler"/>, a putanju računa <see cref="MaterialFolderPath"/>.
/// </summary>
public sealed class StaffMaterialFolderContentForm
{
    public const string EmptyFolderMessage = "  (prazna fascikla)";

    private const string PathSeparator = " › ";
    private const string PathPartOption = "p";

    private readonly GetMaterialStructureForStaffHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public StaffMaterialFolderContentForm(
        GetMaterialStructureForStaffHandler handler,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Prikazuje sadržaj fascikli dok korisnik ne unese prazan red. Koren bez fascikli se samo prikaže.
    /// Struktura se učitava jednom. Vraća poslednju prikazanu fasciklu, a kod neuspeha ispisuje razlog
    /// i vraća grešku iz <see cref="GetMaterialStructureForStaffHandler"/>.
    /// </summary>
    public async Task<MaterialResult<MaterialFolderNode>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var structure = await _handler.HandleAsync(
            new GetMaterialStructureForStaffQuery(requestingUserId, courseOfferingId),
            cancellationToken);

        if (structure.IsFailure)
        {
            _output.WriteLine($"Sadržaj fascikle nije dostupan: {structure.Error.Message}");
            return structure;
        }

        return Browse(structure.Value);
    }

    private MaterialResult<MaterialFolderNode> Browse(MaterialFolderNode root)
    {
        var currentId = root.Id;

        while (true)
        {
            var path = MaterialFolderPath.Find(root, currentId);
            if (path.IsFailure)
                return MaterialResult<MaterialFolderNode>.Failure(
                    path.Error.Code, path.Error.Message, MaterialFolderNode.Empty);

            var current = path.Value[^1];
            WritePath(path.Value);
            WriteContent(current);

            // Koren bez fascikli nema ni gde da se otvori ni gde da se vrati.
            var canGoBack = path.Value.Count > 1;
            if (current.Folders.Count == 0 && !canGoBack)
                return MaterialResult<MaterialFolderNode>.Success(current);

            if (canGoBack)
                _output.WriteLine("Povratak: „p” i broj iz putanje, na primer „p 0” za koren izvođenja.");
            _output.Write(current.Folders.Count == 0
                ? "Izbor (Enter = kraj): "
                : "Redni broj fascikle za otvaranje (Enter = kraj): ");

            var choice = _input.ReadLine();
            if (string.IsNullOrWhiteSpace(choice))
                return MaterialResult<MaterialFolderNode>.Success(current);

            // Delovi putanje se broje od 0 (koren), a podfascikle od 1.
            choice = choice.Trim();
            var isPathPart = choice.StartsWith(PathPartOption, StringComparison.OrdinalIgnoreCase);
            var targets = isPathPart ? path.Value : current.Folders;
            var firstNumber = isPathPart ? 0 : 1;
            var numberText = isPathPart ? choice[PathPartOption.Length..] : choice;

            if (!int.TryParse(numberText, out var number)
                || number < firstNumber
                || number >= firstNumber + targets.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            currentId = targets[number - firstNumber].Id;
        }
    }

    // Prvi deo putanje je koren; on nema naziv, pa se prikazuje kao u izboru odredišta (US-05 i US-06).
    private void WritePath(IReadOnlyList<MaterialFolderNode> path)
    {
        var parts = path.Select((folder, level) =>
            $"{level}. {(level == 0 ? MaterialFolderDestination.Root.Name : folder.Name)}");
        _output.WriteLine($"Putanja: {string.Join(PathSeparator, parts)}");
    }

    private void WriteContent(MaterialFolderNode folder)
    {
        if (folder.IsEmpty)
            _output.WriteLine(EmptyFolderMessage);

        for (var i = 0; i < folder.Folders.Count; i++)
            _output.WriteLine($"  {i + 1}. {folder.Folders[i].Name}");

        foreach (var material in folder.Materials)
        {
            _output.WriteLine(
                $"  - {material.Name} — {StaffMaterialListForm.StateLabel(material.PublicationState)}");
        }
    }
}
