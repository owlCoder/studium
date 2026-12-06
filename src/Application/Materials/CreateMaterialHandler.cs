using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Kreira materijal u stanju nacrta (ST-009, US-01).
/// Redosled provera: otkazan zahtev, zatim pravo pristupa (korisnik mora pripadati nastavnom
/// osoblju tog izvođenja, ST-005), zatim validacija podataka, pa upis.
/// Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>materijal.pristup_odbijen</c>, <c>materijal.validacija</c> i greške repozitorijuma
/// (<c>materijal.duplikat</c>, <c>zahtev.otkazan</c>).
/// Provere identifikatora, izvođenja i naziva su ranije bile u konstruktoru <c>Material</c>;
/// Domain ne sme da zavisi od Application, pa su preseljene ovde, pre pravljenja modela.
/// </summary>
public sealed class CreateMaterialHandler
{
    private readonly IMaterialRepository _repository;
    private readonly IOfferingStaffChecker _staffChecker;

    public CreateMaterialHandler(IMaterialRepository repository, IOfferingStaffChecker staffChecker)
    {
        _repository = repository;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Guid>> HandleAsync(
        CreateMaterialCommand command,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev prijavljujem pre provere osoblja: provera osoblja tada vraća false,
        // pa bi korisnik inače dobio pogrešno "pristup odbijen" umesto "zahtev je otkazan".
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var isStaff = command.RequestingUserId != Guid.Empty
            && command.CourseOfferingId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                command.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može kreirati materijal.");

        var invalid = Validate(command);
        if (invalid.IsFailure)
            return Failure(invalid.Error.Code, invalid.Error.Message);

        var material = new Material(
            Guid.NewGuid(),
            command.CourseOfferingId,
            command.Name,
            command.Description);

        // Ovde je bio most M6 (greška upisa se pretvarala nazad u izuzetak).
        // Sada se greška repozitorijuma (npr. materijal.duplikat, zahtev.otkazan) samo prosleđuje naviše.
        var added = await _repository.AddAsync(material, cancellationToken);
        if (added.IsFailure)
            return Failure(added.Error.Code, added.Error.Message);

        return MaterialResult<Guid>.Success(material.Id);
    }

    // Pravila koja je ranije proveravao konstruktor Material (iste poruke).
    // Identifikator ne proveravamo: pravi ga ovaj handler (Guid.NewGuid()), pa nikad nije prazan.
    private static MaterialResult<Unit> Validate(CreateMaterialCommand command)
    {
        if (command.CourseOfferingId == Guid.Empty)
            return MaterialResult<Unit>.Failure("materijal.validacija", "Izvođenje predmeta mora biti zadato.", new Unit());

        if (string.IsNullOrWhiteSpace(command.Name))
            return MaterialResult<Unit>.Failure("materijal.validacija", "Naziv materijala je obavezan.", new Unit());

        return MaterialResult<Unit>.Success(new Unit());
    }

    private static MaterialResult<Guid> Failure(string code, string message) =>
        MaterialResult<Guid>.Failure(code, message, Guid.Empty);
}
