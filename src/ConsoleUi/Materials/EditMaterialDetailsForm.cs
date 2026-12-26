using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna forma za izmenu naziva i opisa materijala (ST-009, US-02).
/// Prikazuje postojeće podatke; prazan unos (Enter) zadržava postojeću vrednost,
/// a <see cref="ClearDescriptionMarker"/> briše opis.
/// Podatke čita samo preko <see cref="GetMaterialForStaffHandler"/>, pa korisnik koji nije nastavno
/// osoblje izvođenja ne vidi ni naziv ni opis materijala.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo izmene (nastavno osoblje izvođenja,
/// ST-005) proverava <see cref="UpdateMaterialDetailsHandler"/>.
/// </summary>
public sealed class EditMaterialDetailsForm
{
    public const string ClearDescriptionMarker = "-";

    private readonly GetMaterialForStaffHandler _getMaterial;
    private readonly UpdateMaterialDetailsHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public EditMaterialDetailsForm(
        GetMaterialForStaffHandler getMaterial,
        UpdateMaterialDetailsHandler handler,
        TextReader input,
        TextWriter output)
    {
        _getMaterial = getMaterial;
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća <c>true</c> samo ako je izmena sačuvana.
    /// </summary>
    public async Task<bool> RunAsync(
        Guid requestingUserId,
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        // Greške se ne hvataju izuzetkom, nego se čitaju iz rezultata (ADR-0005).
        var query = new GetMaterialForStaffQuery(requestingUserId, materialId);
        var loaded = await _getMaterial.HandleAsync(query, cancellationToken);
        if (loaded.IsFailure)
        {
            _output.WriteLine(DescribeFailure(loaded.Error));
            return false;
        }

        var material = loaded.Value;
        _output.WriteLine("Izmena materijala");
        PrintDetails(material);

        _output.Write($"Novi naziv [{material.Name}]: ");
        var nameInput = _input.ReadLine();
        var newName = string.IsNullOrWhiteSpace(nameInput) ? material.Name : nameInput.Trim();

        _output.Write($"Novi opis [{DisplayDescription(material.Description)}] " +
                      $"(Enter = zadrži, {ClearDescriptionMarker} = obriši): ");
        var descriptionInput = _input.ReadLine();
        var newDescription = descriptionInput?.Trim() switch
        {
            null or "" => material.Description,
            ClearDescriptionMarker => string.Empty,
            var text => text
        };

        if (newName == material.Name && newDescription == material.Description)
        {
            _output.WriteLine("Nema izmena.");
            return false;
        }

        var result = await _handler.HandleAsync(
            new UpdateMaterialDetailsCommand(requestingUserId, materialId, newName, newDescription),
            cancellationToken);

        if (result.IsFailure)
        {
            _output.WriteLine(DescribeFailure(result.Error));
            return false;
        }

        _output.WriteLine("Izmena je sačuvana.");
        PrintSaved(await _getMaterial.HandleAsync(query, cancellationToken));
        return true;
    }

    // Izmena je već sačuvana, pa greška čitanja ne menja ishod, nego se samo prijavljuje.
    private void PrintSaved(MaterialResult<StaffMaterialDetails> saved)
    {
        if (saved.IsFailure)
        {
            _output.WriteLine($"Izmenjeni podaci nisu prikazani: {saved.Error.Message}");
            return;
        }

        PrintDetails(saved.Value);
    }

    private static string DescribeFailure(MaterialError error) =>
        error.Code == "materijal.nije_pronadjen"
            ? "Materijal nije pronađen."
            : $"Izmena nije sačuvana: {error.Message}";

    private void PrintDetails(StaffMaterialDetails material)
    {
        _output.WriteLine($"  Naziv: {material.Name}");
        _output.WriteLine($"  Opis: {DisplayDescription(material.Description)}");
        _output.WriteLine($"  Poslednja izmena: {DisplayLastModified(material.LastModifiedAt)}");
    }

    private static string DisplayDescription(string description) =>
        description.Length == 0 ? "(bez opisa)" : description;

    private static string DisplayLastModified(DateTimeOffset? lastModifiedAt) =>
        lastModifiedAt is null
            ? "nije menjan"
            : lastModifiedAt.Value.ToString("dd.MM.yyyy. HH:mm:ss 'UTC'");
}
