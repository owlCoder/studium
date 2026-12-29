using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za povlačenje materijala (ST-009, US-09).
/// </summary>
public sealed class WithdrawMaterialCommand
{
    public WithdrawMaterialCommand(Guid requestingUserId, Guid materialId)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
}

/// <summary>
/// Slučaj upotrebe: nastavnik povlači objavljen materijal (ST-009, US-09, tačka 1).
/// Redosled: materijal mora postojati → korisnik mora pripadati nastavnom osoblju
/// izvođenja materijala (ST-005) → materijal mora biti objavljen → stanje postaje povučen.
/// Stanje materijala se otkriva tek posle provere prava. Materijal se ne briše.
/// Povučen materijal ostaje vidljiv nastavniku i može se ponovo objaviti preko
/// <see cref="PublishMaterialHandler"/> (tačka 2).
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>,
/// <c>materijal.nije_objavljen</c> i greške repozitorijuma. Ranije je to bio enum
/// <c>WithdrawMaterialOutcome</c> uz izuzetak za zabranu pristupa.
/// Provera stanja je ranije bila i u <c>Material.Withdraw</c>; Domain ne sme da zavisi od
/// Application, pa je ovde jedina.
/// NAPOMENA: dugme „Povuci“ sa potvrdom je tačka 3 US-09.
/// </summary>
public sealed class WithdrawMaterialHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IOfferingStaffChecker _staffChecker;

    public WithdrawMaterialHandler(IMaterialRepository materials, IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        WithdrawMaterialCommand command,
        CancellationToken cancellationToken = default)
    {
        // Provera staff-a za otkazan zahtev vraća false (ST-005 port), pa se otkazivanje
        // proverava prvo, da se ne prijavi kao odbijen pristup (isto kao US-01, US-03, US-07).
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var foundMaterial = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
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
            return Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može povući materijal.");

        if (material.PublicationState != MaterialPublicationState.Published)
            return Failure("materijal.nije_objavljen", "Povući se može samo objavljen materijal.");

        material.Withdraw();

        var saved = await _materials.UpdateAsync(material, cancellationToken);
        if (saved.IsFailure)
            return Failure(saved.Error.Code, saved.Error.Message);

        return MaterialResult<Unit>.Success(new Unit());
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}
