namespace Application.Materials;

/// <summary>
/// Zahtev za uklanjanje jedne spoljne veze iz materijala (ST-009, US-07).
/// </summary>
public sealed class RemoveMaterialExternalLinkCommand
{
    public RemoveMaterialExternalLinkCommand(Guid requestingUserId, Guid materialId, Guid linkId)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
        LinkId = linkId;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
    public Guid LinkId { get; }
}

/// <summary>
/// Slučaj upotrebe: nastavnik uklanja spoljnu vezu iz materijala (ST-009, US-07, tačka 1).
/// Redosled: materijal mora postojati → korisnik mora pripadati nastavnom osoblju
/// izvođenja materijala (ST-005) → veza mora postojati i pripadati tom materijalu →
/// veza se uklanja.
/// Veza se traži tek posle provere prava, pa korisnik bez prava ne može da sazna
/// koje veze postoje. Veza drugog materijala se ne može ukloniti preko ovog materijala.
/// Za razliku od priloga, veza nema sadržaj u skladištu, pa se ništa drugo ne briše.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c>,
/// <c>veza.nije_pronadjena</c>. Ranije je to bio enum <c>RemoveMaterialExternalLinkOutcome</c>
/// uz izuzetak <c>MaterialAccessDeniedException</c> za zabranu pristupa.
/// </summary>
public sealed class RemoveMaterialExternalLinkHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialExternalLinkRepository _links;
    private readonly IOfferingStaffChecker _staffChecker;

    public RemoveMaterialExternalLinkHandler(
        IMaterialRepository materials,
        IMaterialExternalLinkRepository links,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _links = links;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync(
        RemoveMaterialExternalLinkCommand command,
        CancellationToken cancellationToken = default)
    {
        // Repozitorijum veza ne prijavljuje otkazivanje (vodič 4.2), pa se proverava ovde,
        // pre svega ostalog, da se otkazan zahtev ne prijavi kao odbijen pristup (isto kao US-03).
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var foundMaterial = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return Failure(foundMaterial.Error.Code, foundMaterial.Error.Message);

        if (foundMaterial.IsFailure)
            return Failure("materijal.nije_pronadjen", "Materijal ne postoji.");

        var material = foundMaterial.Value;

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
            return Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može uklanjati spoljne veze materijala.");

        // Veza drugog materijala se prijavljuje isto kao nepostojeća, da se ne otkrije da postoji.
        var foundLink = await _links.GetByIdAsync(command.LinkId, cancellationToken);
        if (foundLink.IsFailure && foundLink.Error.Code != "veza.nije_pronadjena")
            return Failure(foundLink.Error.Code, foundLink.Error.Message);

        if (foundLink.IsFailure || foundLink.Value.MaterialId != material.Id)
            return LinkNotFound();

        var link = foundLink.Value;

        // Istovremeni zahtev je mogao da ukloni istu vezu između čitanja i uklanjanja.
        var removed = await _links.RemoveAsync(link.Id, cancellationToken);
        return removed
            ? MaterialResult<Unit>.Success(new Unit())
            : LinkNotFound();
    }

    private static MaterialResult<Unit> LinkNotFound() =>
        Failure("veza.nije_pronadjena", "Veza ne postoji.");

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}
