namespace Application.Materials;

/// <summary>
/// Slučaj upotrebe: izmena naziva i opisa postojećeg materijala (ST-009, US-02).
/// Redosled: materijal mora postojati → korisnik mora pripadati nastavnom osoblju
/// izvođenja materijala (ST-005) → naziv i vreme izmene se proveravaju → izmena se čuva.
/// Podaci se proveravaju tek posle provere prava, pa korisnik bez prava dobija
/// odbijanje pristupa, a ne poruku o nazivu. Odbijen zahtev ne menja materijal.
/// Uspešna izmena beleži vreme poslednje izmene iz zadatog izvora vremena.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>, <c>materijal.validacija</c>
/// i greške repozitorijuma (npr. <c>zahtev.otkazan</c>).
/// Provere naziva i vremena su ranije bile u <c>Material.UpdateDetails</c>; Domain ne sme da
/// zavisi od Application, pa su preseljene ovde, pre poziva modela.
/// </summary>
public sealed class UpdateMaterialDetailsHandler
{
    private readonly IMaterialRepository _repository;
    private readonly IOfferingStaffChecker _staffChecker;
    private readonly TimeProvider _timeProvider;

    public UpdateMaterialDetailsHandler(
        IMaterialRepository repository,
        IOfferingStaffChecker staffChecker,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _staffChecker = staffChecker;
        _timeProvider = timeProvider;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        UpdateMaterialDetailsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var foundMaterial = await _repository.GetByIdAsync(command.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return Failure(foundMaterial.Error.Code, foundMaterial.Error.Message);

        if (foundMaterial.IsFailure)
            return Failure("materijal.nije_pronadjen", "Materijal nije pronađen.");

        var material = foundMaterial.Value;

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može menjati materijal.");

        if (string.IsNullOrWhiteSpace(command.Name))
            return Failure("materijal.validacija", "Naziv materijala je obavezan.");

        var modifiedAt = _timeProvider.GetUtcNow();
        if (modifiedAt == default)
            return Failure("materijal.validacija", "Vreme izmene mora biti zadato.");

        material.UpdateDetails(command.Name, command.Description, modifiedAt);

        var saved = await _repository.UpdateAsync(material, cancellationToken);
        if (saved.IsFailure)
            return Failure(saved.Error.Code, saved.Error.Message);

        return MaterialResult<Unit>.Success(new Unit());
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}
