using Application.Materials;
using Domain.Materials;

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
    /// Vraća identifikator nove fascikle materijala (<see cref="MaterialFolder.RootId"/> = koren izvođenja).
    /// Ako ništa nije izmenjeno, vraća neuspeh: <c>unos.prekinut</c> kad korisnik odustane, a inače grešku iz handlera.
    /// </summary>
    public async Task<MaterialResult<Guid>> RunAsync(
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
            return Failure(structure.Error.Code, structure.Error.Message);
        }

        var destinations = MaterialFolderDestination.ListFrom(structure.Value);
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
                return Failure("unos.prekinut", message);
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

            if (result.IsFailure)
            {
                _output.WriteLine($"Materijal nije premešten: {result.Error.Message}");
                return Failure(result.Error.Code, result.Error.Message);
            }

            _output.WriteLine($"Materijal je premešten u: {destination.Name}.");
            return MaterialResult<Guid>.Success(destination.FolderId);
        }
    }

    private static MaterialResult<Guid> Failure(string code, string message) =>
        MaterialResult<Guid>.Failure(code, message, MaterialFolder.RootId);
}
