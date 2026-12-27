using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz sadržaja jedne fascikle za nastavnika, sa putanjom iznad sadržaja (ST-010, US-12).
/// Pregled počinje u korenu izvođenja, a unos rednog broja otvara podfasciklu.
/// Za razliku od <see cref="StaffMaterialStructureForm"/>, koja prikazuje celo stablo, ovde se vidi
/// samo trenutna fascikla. Prazna fascikla i greška pri učitavanju imaju različite poruke.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo proverava
/// <see cref="GetMaterialStructureForStaffHandler"/>, a putanju računa <see cref="MaterialFolderPath"/>.
/// </summary>
public sealed class StaffMaterialFolderContentForm
{
    public const string EmptyFolderMessage = "  (prazna fascikla)";

    private const string PathSeparator = " › ";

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
    /// Prikazuje sadržaj fascikli dok korisnik ne unese prazan red ili ne otvori fasciklu bez podfascikli.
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
            _output.WriteLine($"Putanja: {string.Join(PathSeparator, path.Value.Select(f => NameOf(f, root)))}");
            WriteContent(current);

            if (current.Folders.Count == 0)
                return MaterialResult<MaterialFolderNode>.Success(current);

            _output.Write("Redni broj fascikle za otvaranje (Enter = kraj): ");
            var choice = _input.ReadLine();
            if (string.IsNullOrWhiteSpace(choice))
                return MaterialResult<MaterialFolderNode>.Success(current);

            if (!int.TryParse(choice, out var number) || number < 1 || number > current.Folders.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            currentId = current.Folders[number - 1].Id;
        }
    }

    // Koren nema naziv, pa se prikazuje isto kao u izboru odredišta (US-05 i US-06).
    private static string NameOf(MaterialFolderNode folder, MaterialFolderNode root) =>
        folder.Id == root.Id ? MaterialFolderDestination.Root.Name : folder.Name;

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
