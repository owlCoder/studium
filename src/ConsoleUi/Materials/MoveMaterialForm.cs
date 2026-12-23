using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna akcija „Premesti u…” za materijal (ST-010, US-06): nudi koren izvođenja i sve
/// fascikle izvođenja (podfascikle uvučene ispod nadređene), pa premešta materijal u izabrano
/// odredište. Neispravan izbor ponavlja pitanje, a prazan red ili kraj ulaza odustaje bez izmene.
/// Forma je samo prezentacija: odredišta čita kroz <see cref="GetMaterialStructureForStaffHandler"/>,
/// a pravo pristupa (ST-005), postojanje fascikle i upis sprovodi <see cref="MoveMaterialToFolderHandler"/>.
/// </summary>
public sealed class MoveMaterialForm
{
    private const string RootLabel = "Koren izvođenja";

    private readonly GetMaterialStructureForStaffHandler _structureHandler;
    private readonly MoveMaterialToFolderHandler _moveHandler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public MoveMaterialForm(
        GetMaterialStructureForStaffHandler structureHandler,
        MoveMaterialToFolderHandler moveHandler,
        TextReader input,
        TextWriter output)
    {
        _structureHandler = structureHandler;
        _moveHandler = moveHandler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća uspeh ako je materijal premešten. Ako ništa nije izmenjeno, vraća neuspeh:
    /// <c>unos.prekinut</c> kad korisnik odustane, a inače grešku iz handlera.
    /// </summary>
    public async Task<MaterialResult<Unit>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine("Premesti u…");

        var structure = await _structureHandler.HandleAsync(
            new GetMaterialStructureForStaffQuery(requestingUserId, courseOfferingId),
            cancellationToken);

        if (structure.IsFailure)
        {
            _output.WriteLine($"Materijal nije premešten: {structure.Error.Message}");
            return MaterialResult<Unit>.Failure(structure.Error.Code, structure.Error.Message, new Unit());
        }

        var destinations = Destinations(structure.Value);
        for (var i = 0; i < destinations.Count; i++)
            _output.WriteLine($"  {i}. {destinations[i].Label}");

        while (true)
        {
            _output.Write("Redni broj odredišta (Enter = odustani): ");
            var choice = _input.ReadLine();

            if (string.IsNullOrWhiteSpace(choice))
            {
                if (choice is null)
                    _output.WriteLine();
                const string message = "Premeštanje je prekinuto. Materijal nije premešten.";
                _output.WriteLine(message);
                return MaterialResult<Unit>.Failure("unos.prekinut", message, new Unit());
            }

            if (!int.TryParse(choice.Trim(), out var number) || number < 0 || number >= destinations.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            var destination = destinations[number];
            var result = await _moveHandler.HandleAsync(
                new MoveMaterialToFolderCommand(requestingUserId, materialId, destination.FolderId),
                cancellationToken);

            _output.WriteLine(result.IsSuccess
                ? $"Materijal je premešten u: {destination.Name}."
                : $"Materijal nije premešten: {result.Error.Message}");
            return result;
        }
    }

    // Koren je uvek prvi (redni broj 0); fascikle idu redom kao u prikazu strukture (US-04).
    private static List<Destination> Destinations(MaterialFolderNode root)
    {
        var destinations = new List<Destination> { new(null, RootLabel, RootLabel) };
        AddFolders(root, string.Empty, destinations);
        return destinations;
    }

    private static void AddFolders(MaterialFolderNode node, string indent, List<Destination> destinations)
    {
        foreach (var folder in node.Folders)
        {
            destinations.Add(new Destination(folder.Id, folder.Name, indent + folder.Name));
            AddFolders(folder, indent + "    ", destinations);
        }
    }

    /// <summary>Odredište u listi; <c>FolderId</c> <c>null</c> je koren izvođenja.</summary>
    private sealed class Destination
    {
        public Destination(Guid? folderId, string name, string label)
        {
            FolderId = folderId;
            Name = name;
            Label = label;
        }

        public Guid? FolderId { get; }
        public string Name { get; }
        public string Label { get; }
    }
}
