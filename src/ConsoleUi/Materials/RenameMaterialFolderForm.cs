using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna forma za unos novog naziva fascikle (ST-010, preimenovanje foldera).
/// Zauzet naziv ponavlja pitanje, a prazan red ili kraj ulaza odustaje bez izmene.
/// Forma je samo prezentacija: pravo pristupa (ST-005), jedinstvenost naziva na nivou i izmenu
/// sprovodi <see cref="RenameMaterialFolderHandler"/>.
/// </summary>
public sealed class RenameMaterialFolderForm
{
    private readonly RenameMaterialFolderHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public RenameMaterialFolderForm(
        RenameMaterialFolderHandler handler,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća preimenovanu fasciklu. Ako ništa nije izmenjeno, vraća neuspeh: <c>unos.prekinut</c>
    /// kad korisnik odustane, a inače grešku iz <see cref="RenameMaterialFolderHandler"/>.
    /// </summary>
    public async Task<MaterialResult<MaterialFolder>> RunAsync(
        Guid requestingUserId,
        Guid folderId,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine("Preimenovanje fascikle");

        while (true)
        {
            _output.Write("Novi naziv (Enter = odustani): ");
            var name = _input.ReadLine();

            if (string.IsNullOrWhiteSpace(name))
            {
                if (name is null)
                    _output.WriteLine();
                const string message = "Preimenovanje je prekinuto. Fascikla nije preimenovana.";
                _output.WriteLine(message);
                return MaterialResult<MaterialFolder>.Failure("unos.prekinut", message, new MaterialFolder());
            }

            var result = await _handler.HandleAsync(
                new RenameMaterialFolderCommand(requestingUserId, folderId, name),
                cancellationToken);

            if (result.IsSuccess)
            {
                _output.WriteLine("Fascikla je preimenovana.");
                _output.WriteLine($"  Naziv: {result.Value.Name}");
                return result;
            }

            if (result.Error.Code != "fascikla.naziv_zauzet")
            {
                _output.WriteLine($"Fascikla nije preimenovana: {result.Error.Message}");
                return result;
            }

            // Zauzet naziv korisnik može odmah da ispravi, pa se pitanje ponavlja.
            _output.WriteLine(result.Error.Message);
        }
    }
}
