using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za dodavanje spoljne veze materijalu (ST-009, US-03).
/// </summary>
public sealed class AddMaterialExternalLinkCommand
{
    public AddMaterialExternalLinkCommand(Guid requestingUserId, Guid materialId, string url)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
        Url = url;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
    public string Url { get; }
}

/// <summary>
/// Slučaj upotrebe: nastavnik dodaje spoljnu vezu materijalu (ST-009, US-03).
/// Redosled: materijal mora postojati → korisnik mora pripadati nastavnom osoblju
/// izvođenja materijala (ST-005) → adresa mora biti puna web adresa
/// (<see cref="MaterialExternalLinkRules"/>) → veza se upisuje.
/// Adresa se proverava tek posle provere prava, pa korisnik bez prava dobija odbijanje
/// pristupa, a ne poruku o adresi. Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class AddMaterialExternalLinkHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialExternalLinkRepository _links;
    private readonly IOfferingStaffChecker _staffChecker;

    public AddMaterialExternalLinkHandler(
        IMaterialRepository materials,
        IMaterialExternalLinkRepository links,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _links = links;
        _staffChecker = staffChecker;
    }

    /// <summary>
    /// Vraća identifikator nove veze. Neuspeh (vrednost je <see cref="Guid.Empty"/>):
    /// <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c> (korisnik nije zadat ili
    /// ne pripada nastavnom osoblju izvođenja), <c>veza.validacija</c> (adresa nije puna web adresa),
    /// <c>zahtev.otkazan</c> (otkazan zahtev, proverava se pre svega ostalog),
    /// ili greška upisa iz skladišta (<c>veza.duplikat</c>, <c>zahtev.otkazan</c>).
    /// </summary>
    public async Task<MaterialResult<Guid>> HandleAsync(
        AddMaterialExternalLinkCommand command,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi: provera osoblja za otkazan zahtev vraća false,
        // pa bi se inače pogrešno prijavio kao materijal.pristup_odbijen (isto kao US-01).
        if (cancellationToken.IsCancellationRequested)
            return MaterialResult<Guid>.Failure("zahtev.otkazan", "Zahtev je otkazan.", Guid.Empty);

        var foundMaterial = await _materials.GetByIdAsync(command.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return MaterialResult<Guid>.Failure(foundMaterial.Error.Code, foundMaterial.Error.Message, Guid.Empty);

        if (foundMaterial.IsFailure)
        {
            return MaterialResult<Guid>.Failure(
                "materijal.nije_pronadjen",
                "Materijal ne postoji.",
                Guid.Empty);
        }

        var material = foundMaterial.Value;

        var isStaff = command.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                command.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
        {
            return MaterialResult<Guid>.Failure(
                "materijal.pristup_odbijen",
                "Samo nastavno osoblje izvođenja može dodavati spoljne veze materijala.",
                Guid.Empty);
        }

        var link = MaterialExternalLinkRules.Create(Guid.NewGuid(), material.Id, command.Url);
        if (link.IsFailure)
            return MaterialResult<Guid>.Failure(link.Error.Code, link.Error.Message, Guid.Empty);

        var saved = await _links.AddAsync(link.Value, cancellationToken);
        if (saved.IsFailure)
            return MaterialResult<Guid>.Failure(saved.Error.Code, saved.Error.Message, Guid.Empty);

        return MaterialResult<Guid>.Success(link.Value.Id);
    }
}
