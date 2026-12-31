using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna akcija „Premesti u…” za fasciklu (ST-010, US-08): nudi koren izvođenja i sve fascikle
/// prikazane strukture, pa premešta fasciklu sa svim sadržajem u izabrano odredište.
/// Neispravan izbor ponavlja pitanje, a prazan red ili kraj ulaza odustaje bez izmene.
/// Forma je samo prezentacija: pravo pristupa (ST-005), ciklus i naziv na novom nivou proverava
/// <see cref="MoveMaterialFolderHandler"/>, a forma ispisuje razlog odbijanja.
/// </summary>
public sealed class MoveMaterialFolderForm
{
    private readonly MoveMaterialFolderHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public MoveMaterialFolderForm(MoveMaterialFolderHandler handler, TextReader input, TextWriter output)
    {
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća identifikator nove nadređene fascikle (<see cref="MaterialFolder.RootId"/> = koren izvođenja).
    /// Ako ništa nije izmenjeno, vraća neuspeh: <c>unos.prekinut</c> kad korisnik odustane,
    /// a inače grešku iz <see cref="MoveMaterialFolderHandler"/>.
    /// </summary>
    public async Task<MaterialResult<Guid>> RunAsync(
        Guid requestingUserId,
        MaterialFolderNode folder,
        MaterialFolderNode root,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine($"Premesti fasciklu „{folder.Name}” u…");

        var destinations = MaterialFolderDestination.ListFrom(root);
        for (var i = 0; i < destinations.Count; i++)
            _output.WriteLine($"  {i}. {destinations[i].Label}");

        while (true)
        {
            _output.Write("Redni broj odredišta (Enter = odustani): ");
            var choice = _input.ReadLine();

            if (string.IsNullOrWhiteSpace(choice))
            {
                const string message = "Premeštanje je prekinuto. Fascikla nije premeštena.";
                _output.WriteLine(message);
                return Failure("unos.prekinut", message);
            }

            if (!int.TryParse(choice.Trim(), out var number) || number < 0 || number >= destinations.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            var destination = destinations[number];
            var result = await _handler.HandleAsync(
                new MoveMaterialFolderCommand(requestingUserId, folder.Id, destination.FolderId),
                cancellationToken);

            if (result.IsFailure)
            {
                _output.WriteLine($"Fascikla nije premeštena: {result.Error.Message}");
                return Failure(result.Error.Code, result.Error.Message);
            }

            _output.WriteLine($"Fascikla „{folder.Name}” je premeštena u: {destination.Name}.");
            return MaterialResult<Guid>.Success(destination.FolderId);
        }
    }

    private static MaterialResult<Guid> Failure(string code, string message) =>
        MaterialResult<Guid>.Failure(code, message, MaterialFolder.RootId);
}
