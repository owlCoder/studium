using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna forma za unos naziva nove fascikle u korenu izvođenja (ST-010, US-01).
/// Prazan ili zauzet naziv ponavlja pitanje, a kraj ulaza odustaje bez upisa.
/// Forma je samo prezentacija: pravo pristupa (ST-005), jedinstvenost naziva i redosled
/// sprovodi <see cref="CreateMaterialFolderHandler"/>.
/// </summary>
public sealed class CreateMaterialFolderForm
{
    private readonly CreateMaterialFolderHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public CreateMaterialFolderForm(
        CreateMaterialFolderHandler handler,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća kreiranu fasciklu. Ako ništa nije sačuvano, vraća neuspeh: <c>unos.prekinut</c>
    /// za kraj ulaza, a inače grešku iz <see cref="CreateMaterialFolderHandler"/>.
    /// </summary>
    public async Task<MaterialResult<MaterialFolder>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine("Nova fascikla (u korenu izvođenja)");

        while (true)
        {
            _output.Write("Naziv (obavezno): ");
            var name = _input.ReadLine();

            if (name is null)
            {
                _output.WriteLine();
                const string message = "Unos je prekinut. Fascikla nije kreirana.";
                _output.WriteLine(message);
                return MaterialResult<MaterialFolder>.Failure("unos.prekinut", message, new MaterialFolder());
            }

            var nameCheck = MaterialFolderNameRules.Validate(name);
            if (nameCheck.IsFailure)
            {
                _output.WriteLine(nameCheck.Error.Message);
                continue;
            }

            var result = await _handler.HandleAsync(
                new CreateMaterialFolderCommand(requestingUserId, courseOfferingId, name),
                cancellationToken);

            if (result.IsSuccess)
            {
                _output.WriteLine("Fascikla je sačuvana.");
                _output.WriteLine($"  Naziv: {result.Value.Name}");
                // Redosled se čuva od 0, a korisniku se prikazuje od 1.
                _output.WriteLine($"  Mesto: {result.Value.SortOrder + 1}");
                return result;
            }

            if (result.Error.Code != "fascikla.naziv_zauzet")
            {
                _output.WriteLine($"Fascikla nije kreirana: {result.Error.Message}");
                return result;
            }

            // Zauzet naziv korisnik može odmah da ispravi, pa se pitanje ponavlja.
            _output.WriteLine(result.Error.Message);
        }
    }
}
