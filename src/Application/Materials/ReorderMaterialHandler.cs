namespace Application.Materials;

/// <summary>
/// Pomera materijal za jedno mesto gore ili dole u njegovoj fascikli (ST-010, US-09).
/// Redosled provera: otkazan zahtev, zatim materijal mora postojati, zatim pravo pristupa
/// (korisnik mora pripadati nastavnom osoblju izvođenja materijala, ST-005), pa pomeranje.
/// Susedni materijal bira repozitorijum, nedeljivo sa izmenom. Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>,
/// <c>materijal.na_granici_nivoa</c> i greške repozitorijuma.
/// </summary>
public sealed class ReorderMaterialHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IOfferingStaffChecker _staffChecker;

    public ReorderMaterialHandler(IMaterialRepository materials, IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        ReorderMaterialCommand command,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup.
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        // Materijal mora postojati
        var found = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        // Pravo pristupa
        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                found.Value.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
        {
            return Failure(
                "materijal.pristup_odbijen",
                "Samo nastavno osoblje izvođenja može menjati redosled materijala.");
        }

        return await _materials.ReorderAsync(found.Value.Id, command.Direction, cancellationToken);
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}
