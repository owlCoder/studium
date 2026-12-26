using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna forma za unos naziva i opisa novog materijala (ST-009).
/// Naziv je obavezan: prazan unos ponavlja pitanje, a kraj ulaza odustaje
/// bez upisa. Opis nije obavezan (Enter = bez opisa).
/// Forma je samo prezentacija: pravo pristupa (ST-005) i validaciju
/// i dalje sprovodi <see cref="CreateMaterialHandler"/>.
/// </summary>
public sealed class CreateMaterialForm
{
    private readonly CreateMaterialHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public CreateMaterialForm(
        CreateMaterialHandler handler,
        TextReader input,
        TextWriter output)
    {
        // ThrowIfNull čuvari su uklonjeni (ADR-0005): zavisnosti nisu nullable,
        // pa na null upozorava kompajler, a ne izuzetak u toku rada.
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća identifikator kreiranog materijala. Ako ništa nije sačuvano, vraća neuspeh:
    /// <c>unos.prekinut</c> za kraj ulaza pre naziva, a inače grešku iz <see cref="CreateMaterialHandler"/>.
    /// </summary>
    public async Task<MaterialResult<Guid>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine("Novi materijal (čuva se kao nacrt)");

        string? name;
        while (true)
        {
            _output.Write("Naziv (obavezno): ");
            name = _input.ReadLine();

            if (name is null)
            {
                _output.WriteLine();
                const string message = "Unos je prekinut. Materijal nije kreiran.";
                _output.WriteLine(message);
                return MaterialResult<Guid>.Failure("unos.prekinut", message, Guid.Empty);
            }

            if (!string.IsNullOrWhiteSpace(name))
                break;

            _output.WriteLine("Naziv materijala je obavezan.");
        }

        _output.Write("Opis (Enter = bez opisa): ");
        var description = _input.ReadLine();

        // Handler više ne baca izuzetke, nego vraća MaterialResult. Umesto dva catch bloka
        // (pristup odbijen, neispravan naziv) dovoljna je jedna provera IsFailure;
        // poruka korisniku je ista kao ranije.
        var result = await _handler.HandleAsync(
            new CreateMaterialCommand(requestingUserId, courseOfferingId, name, description),
            cancellationToken);

        if (result.IsFailure)
        {
            _output.WriteLine($"Materijal nije kreiran: {result.Error.Message}");
            return result;
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        _output.WriteLine("Materijal je sačuvan kao nacrt.");
        _output.WriteLine($"  Naziv: {name.Trim()}");
        _output.WriteLine($"  Opis: {(trimmedDescription.Length == 0 ? "(bez opisa)" : trimmedDescription)}");
        _output.WriteLine("  Stanje: nacrt");
        return result;
    }
}
