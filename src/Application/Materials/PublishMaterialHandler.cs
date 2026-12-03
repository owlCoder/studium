using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za objavu materijala (ST-009, US-08).
/// </summary>
public sealed record PublishMaterialCommand(Guid RequestingUserId, Guid MaterialId);

/// <summary>
/// Slučaj upotrebe: nastavnik objavljuje materijal (ST-009, US-08, tačka 1).
/// Redosled: materijal mora postojati → korisnik mora pripadati nastavnom osoblju
/// izvođenja materijala (ST-005) → materijal mora biti nacrt → stanje postaje objavljen.
/// Stanje materijala se otkriva tek posle provere prava.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>, <c>materijal.nije_nacrt</c>
/// i greške repozitorijuma (npr. <c>zahtev.otkazan</c>). Ranije je to bio enum
/// <c>PublishMaterialOutcome</c> uz izuzetak za zabranu pristupa.
/// Provera stanja je ranije bila i u <c>Material.Publish</c>; Domain ne sme da zavisi od
/// Application, pa je ovde jedina.
/// NAPOMENA: odbijanje objave kada prilogu nedostaje datoteka je tačka 2 US-08.
/// </summary>
public sealed class PublishMaterialHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IOfferingStaffChecker _staffChecker;

    public PublishMaterialHandler(IMaterialRepository materials, IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        PublishMaterialCommand command,
        CancellationToken cancellationToken = default)
    {
        var material = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (material is null)
            return Failure("materijal.nije_pronadjen", "Materijal nije pronađen.");

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može objaviti materijal.");

        if (material.PublicationState != MaterialPublicationState.Draft)
            return Failure("materijal.nije_nacrt", "Objaviti se može samo materijal u stanju nacrta.");

        material.Publish();

        var saved = await _materials.UpdateAsync(material, cancellationToken);
        if (saved.IsFailure)
            return Failure(saved.Error.Code, saved.Error.Message);

        return MaterialResult<Unit>.Success(new Unit());
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}
