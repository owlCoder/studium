using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna forma za unos novog naziva fascikle (ST-010, preimenovanje foldera).
/// Prazan ili zauzet naziv ponavlja pitanje, a kraj ulaza odustaje bez izmene.
/// Forma je samo prezentacija: pravo pristupa (ST-005), jedinstvenost naziva na nivou i izmenu
/// sprovodi <see cref="RenameMaterialFolderHandler"/>; pravilo o obaveznom nazivu je u
/// <see cref="MaterialFolderNameRules"/> i deli se sa kreiranjem fascikle.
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
    /// za kraj ulaza, a inače grešku iz <see cref="RenameMaterialFolderHandler"/>.
    /// </summary>
    public async Task<MaterialResult<MaterialFolder>> RunAsync(
        Guid requestingUserId,
        Guid folderId,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine("Preimenovanje fascikle");

        while (true)
        {
            _output.Write("Novi naziv (obavezno): ");
            var name = _input.ReadLine();

            if (name is null)
            {
                _output.WriteLine();
                const string message = "Unos je prekinut. Fascikla nije preimenovana.";
                _output.WriteLine(message);
                return MaterialResult<MaterialFolder>.Failure("unos.prekinut", message, new MaterialFolder());
            }

            var validName = MaterialFolderNameRules.Validate(name);
            if (validName.IsFailure)
            {
                _output.WriteLine(validName.Error.Message);
                continue;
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
