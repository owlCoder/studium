using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna lista materijala izvođenja za nastavnika (ST-009, US-08, tačka 3):
/// uz svaki materijal prikazuje oznaku stanja (nacrt, objavljen, povučen),
/// a uz nacrt i povučen materijal (ponovna objava, US-09) dugme <see cref="PublishButton"/>.
/// Dugme se „pritiska” unosom rednog broja materijala.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo na listu proverava
/// <see cref="ListMaterialsForStaffHandler"/>, a pravo i uslove objave
/// (stanje, sačuvane datoteke priloga) <see cref="PublishMaterialHandler"/>.
/// Greške se ne hvataju izuzecima, nego se čitaju iz rezultata handlera (ADR-0005).
/// Posle uspešne objave lista se ponovo ispisuje sa novim stanjem.
/// </summary>
public sealed class StaffMaterialListForm
{
    public const string PublishButton = "[Objavi]";

    private readonly ListMaterialsForStaffHandler _listHandler;
    private readonly PublishMaterialHandler _publishHandler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public StaffMaterialListForm(
        ListMaterialsForStaffHandler listHandler,
        PublishMaterialHandler publishHandler,
        TextReader input,
        TextWriter output)
    {
        _listHandler = listHandler;
        _publishHandler = publishHandler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Ispisuje listu i nudi objavu nacrta. Vraća <c>true</c> samo ako je materijal objavljen.
    /// </summary>
    public async Task<bool> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var listed = await ShowListAsync(requestingUserId, courseOfferingId, cancellationToken);
        if (listed.IsFailure)
            return false;

        var materials = listed.Value;
        if (!materials.Any(m => CanBePublished(m.PublicationState)))
            return false;

        _output.Write($"Redni broj materijala za {PublishButton} (Enter = bez objave): ");
        var choice = _input.ReadLine();
        if (string.IsNullOrWhiteSpace(choice))
            return false;

        if (!int.TryParse(choice.Trim(), out var number) || number < 1 || number > materials.Count)
        {
            _output.WriteLine("Neispravan izbor.");
            return false;
        }

        var selected = materials[number - 1];
        var result = await _publishHandler.HandleAsync(
            new PublishMaterialCommand(requestingUserId, selected.Id),
            cancellationToken);

        if (result.IsSuccess)
        {
            _output.WriteLine($"Materijal „{selected.Name}” je objavljen.");
            await ShowListAsync(requestingUserId, courseOfferingId, cancellationToken);
            return true;
        }

        _output.WriteLine(result.Error.Code switch
        {
            "materijal.nije_pronadjen" => "Materijal nije pronađen.",
            "materijal.nije_nacrt" => "Objava odbijena: materijal je već objavljen.",
            // Poruka handlera već navodi nazive priloga bez datoteke.
            "materijal.nedostaju_datoteke" =>
                $"{result.Error.Message} Materijal ostaje {StateLabel(selected.PublicationState).ToLowerInvariant()}.",
            _ => $"Objava odbijena: {result.Error.Message}"
        });
        return false;
    }

    /// <summary>
    /// Oznaka stanja objave koja se prikazuje u listi.
    /// </summary>
    public static string StateLabel(MaterialPublicationState state) => state switch
    {
        MaterialPublicationState.Draft => "Nacrt",
        MaterialPublicationState.Published => "Objavljen",
        MaterialPublicationState.Withdrawn => "Povučen",
        _ => "Nepoznato stanje"
    };

    /// <summary>
    /// Da li se uz materijal prikazuje dugme <see cref="PublishButton"/>:
    /// nacrt (US-08) i povučen materijal (ponovna objava, US-09).
    /// </summary>
    public static bool CanBePublished(MaterialPublicationState state) =>
        state is MaterialPublicationState.Draft or MaterialPublicationState.Withdrawn;

    /// <summary>
    /// Ispisuje listu ili razlog zašto nije dostupna i vraća rezultat handlera liste,
    /// da pozivalac neuspeh pročita iz <c>IsFailure</c>, a ne iz <c>null</c> (ADR-0005).
    /// </summary>
    private async Task<MaterialResult<IReadOnlyList<StaffMaterialListItem>>> ShowListAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken)
    {
        var result = await _listHandler.HandleAsync(
            new ListMaterialsForStaffQuery(requestingUserId, courseOfferingId),
            cancellationToken);

        if (result.IsFailure)
        {
            _output.WriteLine($"Lista materijala nije dostupna: {result.Error.Message}");
            return result;
        }

        var materials = result.Value;
        _output.WriteLine($"Materijali izvođenja ({materials.Count}):");
        for (var i = 0; i < materials.Count; i++)
        {
            var material = materials[i];
            var button = CanBePublished(material.PublicationState)
                ? $" {PublishButton}"
                : string.Empty;

            _output.WriteLine($"  {i + 1}. {material.Name} — {StateLabel(material.PublicationState)}{button}");
        }

        return result;
    }
}
