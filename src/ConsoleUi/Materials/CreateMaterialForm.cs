using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna forma za unos naziva i opisa novog materijala (ST-009) i izbor fascikle
/// u koju materijal ide (ST-010, US-05).
/// Naziv je obavezan: prazan unos ponavlja pitanje, a kraj ulaza odustaje
/// bez upisa. Opis i fascikla nisu obavezni (Enter = bez opisa, odnosno koren izvođenja).
/// Ako izvođenje nema fascikli, forma ne pita za fasciklu i materijal ide u koren.
/// Forma je samo prezentacija: fascikle čita kroz <see cref="GetMaterialStructureForStaffHandler"/>,
/// a pravo pristupa (ST-005), validaciju i pripadnost fascikle izvođenju
/// i dalje sprovodi <see cref="CreateMaterialHandler"/>.
/// </summary>
public sealed class CreateMaterialForm
{
    private readonly GetMaterialStructureForStaffHandler _structureHandler;
    private readonly CreateMaterialHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public CreateMaterialForm(
        GetMaterialStructureForStaffHandler structureHandler,
        CreateMaterialHandler handler,
        TextReader input,
        TextWriter output)
    {
        // ThrowIfNull čuvari su uklonjeni (ADR-0005): zavisnosti nisu nullable,
        // pa na null upozorava kompajler, a ne izuzetak u toku rada.
        _structureHandler = structureHandler;
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća identifikator kreiranog materijala. Ako ništa nije sačuvano, vraća neuspeh:
    /// <c>unos.prekinut</c> za kraj ulaza pre naziva, a inače grešku čitanja strukture ili
    /// grešku iz <see cref="CreateMaterialHandler"/>.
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

        // Ako fascikle ne mogu da se pročitaju, materijal se ne pravi: inače bi prećutno otišao u koren.
        var structure = await _structureHandler.HandleAsync(
            new GetMaterialStructureForStaffQuery(requestingUserId, courseOfferingId),
            cancellationToken);
        // Izuzetak je korisnik bez prava: struktura je tada prazna, pa ne vidi fascikle, a
        // kreiranje odbija CreateMaterialHandler svojom porukom.
        if (structure.IsFailure && structure.Error.Code != "fascikla.pristup_odbijen")
        {
            _output.WriteLine($"Materijal nije kreiran: {structure.Error.Message}");
            return MaterialResult<Guid>.Failure(structure.Error.Code, structure.Error.Message, Guid.Empty);
        }

        var destination = ReadDestination(MaterialFolderDestination.ListFrom(structure.Value));

        // Handler više ne baca izuzetke, nego vraća MaterialResult. Umesto dva catch bloka
        // (pristup odbijen, neispravan naziv) dovoljna je jedna provera IsFailure;
        // poruka korisniku je ista kao ranije.
        var result = await _handler.HandleAsync(
            new CreateMaterialCommand(requestingUserId, courseOfferingId, name, description, destination.FolderId),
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
        _output.WriteLine($"  Fascikla: {destination.Name}");
        _output.WriteLine("  Stanje: nacrt");
        return result;
    }

    // Neispravan broj ponavlja pitanje; prazan red ili kraj ulaza znači koren, jer fascikla nije obavezna.
    private MaterialFolderDestination ReadDestination(IReadOnlyList<MaterialFolderDestination> destinations)
    {
        if (destinations.Count == 1)
            return MaterialFolderDestination.Root;

        _output.WriteLine("Fascikla materijala:");
        for (var i = 0; i < destinations.Count; i++)
            _output.WriteLine($"  {i}. {destinations[i].Label}");

        while (true)
        {
            _output.Write("Redni broj fascikle (Enter = koren izvođenja): ");
            var choice = _input.ReadLine();

            if (string.IsNullOrWhiteSpace(choice))
                return MaterialFolderDestination.Root;

            if (int.TryParse(choice.Trim(), out var number) && number >= 0 && number < destinations.Count)
                return destinations[number];

            _output.WriteLine("Neispravan izbor.");
        }
    }
}
