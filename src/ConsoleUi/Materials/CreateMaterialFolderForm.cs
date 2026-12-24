using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna forma za unos naziva nove fascikle u korenu izvođenja (ST-010, US-01)
/// ili u izabranoj fascikli (US-02).
/// Prazan ili zauzet naziv ponavlja pitanje, a kraj ulaza odustaje bez upisa.
/// Forma je samo prezentacija: pravo pristupa (ST-005), nadređenu fasciklu, jedinstvenost
/// naziva i redosled sprovodi <see cref="CreateMaterialFolderHandler"/>.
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
    /// Pravi fasciklu u korenu izvođenja i vraća je. Ako ništa nije sačuvano, vraća neuspeh: <c>unos.prekinut</c>
    /// za kraj ulaza, a inače grešku iz <see cref="CreateMaterialFolderHandler"/>.
    /// </summary>
    public Task<MaterialResult<MaterialFolder>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine("Nova fascikla (u korenu izvođenja)");
        return CreateAsync(requestingUserId, courseOfferingId, parentFolderId: null, cancellationToken);
    }

    /// <summary>
    /// Pravi podfasciklu u fascikli <paramref name="parent"/> (US-02). Unos i ishodi su isti
    /// kao kod kreiranja u korenu.
    /// </summary>
    public Task<MaterialResult<MaterialFolder>> RunInFolderAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        MaterialFolderNode parent,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine($"Nova podfascikla (u fascikli „{parent.Name}”)");
        return CreateAsync(requestingUserId, courseOfferingId, parent.Id, cancellationToken);
    }

    private async Task<MaterialResult<MaterialFolder>> CreateAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        Guid? parentFolderId,
        CancellationToken cancellationToken)
    {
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
                new CreateMaterialFolderCommand(requestingUserId, courseOfferingId, name, parentFolderId),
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
