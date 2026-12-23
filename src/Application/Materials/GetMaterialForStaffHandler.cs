using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev nastavnog osoblja za podatke jednog materijala (ST-009).
/// </summary>
public sealed class GetMaterialForStaffQuery
{
    public GetMaterialForStaffQuery(Guid requestingUserId, Guid materialId)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
}

/// <summary>
/// Podaci materijala koje vidi nastavno osoblje: naziv, opis, stanje objave, vreme poslednje izmene,
/// spoljne veze i prilozi (bez ključa skladišta).
/// Prazan konstruktor pravi prazne podatke, koje rezultat nosi kod neuspeha (ADR-0005).
/// </summary>
public sealed class StaffMaterialDetails
{
    public StaffMaterialDetails()
        : this(
            new Material(),
            Array.Empty<MaterialDetailsLink>(),
            Array.Empty<MaterialDetailsAttachment>())
    {
    }

    public StaffMaterialDetails(
        Material material,
        IReadOnlyList<MaterialDetailsLink> links,
        IReadOnlyList<MaterialDetailsAttachment> attachments)
    {
        Id = material.Id;
        Name = material.Name;
        Description = material.Description;
        PublicationState = material.PublicationState;
        LastModifiedAt = material.LastModifiedAt;
        Links = links;
        Attachments = attachments;
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Description { get; }
    public MaterialPublicationState PublicationState { get; }

    /// <summary>Vreme poslednje izmene; <c>null</c> znači da materijal nije menjan.</summary>
    public DateTimeOffset? LastModifiedAt { get; }

    public IReadOnlyList<MaterialDetailsLink> Links { get; }
    public IReadOnlyList<MaterialDetailsAttachment> Attachments { get; }
}

/// <summary>
/// Slučaj upotrebe: nastavno osoblje otvara materijal svog izvođenja u bilo kom stanju (ST-009).
/// Koriste ga konzolne forme za izmenu, povlačenje, otpremanje priloga i uklanjanje priloga i veza,
/// da ne bi same čitale repozitorijum pre provere prava.
/// Redosled: zahtev nije otkazan → materijal mora postojati → korisnik mora pripadati nastavnom
/// osoblju izvođenja materijala (ST-005, <see cref="IOfferingStaffChecker"/>) → čitaju se veze i prilozi.
/// Podaci se vraćaju tek posle provere prava, pa korisnik bez prava ne saznaje ni naziv ni stanje materijala.
/// Prikaz za studenta je poseban slučaj upotrebe (<see cref="GetMaterialDetailsHandler"/>).
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class GetMaterialForStaffHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialExternalLinkRepository _links;
    private readonly IMaterialAttachmentRepository _attachments;
    private readonly IOfferingStaffChecker _staffChecker;

    public GetMaterialForStaffHandler(
        IMaterialRepository materials,
        IMaterialExternalLinkRepository links,
        IMaterialAttachmentRepository attachments,
        IOfferingStaffChecker staffChecker)
    {
        _materials = materials;
        _links = links;
        _attachments = attachments;
        _staffChecker = staffChecker;
    }

    /// <summary>
    /// Vraća podatke materijala, sa vezama i prilozima uređenim azbučno.
    /// Neuspeh (vrednost su prazni podaci): <c>zahtev.otkazan</c> (proverava se pre svega ostalog),
    /// <c>materijal.nije_pronadjen</c>, <c>materijal.pristup_odbijen</c> (korisnik nije zadat ili
    /// nije nastavno osoblje izvođenja materijala).
    /// </summary>
    public async Task<MaterialResult<StaffMaterialDetails>> HandleAsync(
        GetMaterialForStaffQuery query,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi, jer provera osoblja tada vraća false,
        // pa bi se inače prijavio kao odbijen pristup.
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var foundMaterial = await _materials.GetByIdAsync(query.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return Failure(foundMaterial.Error.Code, foundMaterial.Error.Message);

        if (foundMaterial.IsFailure)
            return Failure("materijal.nije_pronadjen", "Materijal nije pronađen.");

        var material = foundMaterial.Value;

        var isStaff = query.RequestingUserId != Guid.Empty
            && await _staffChecker.IsStaffOnOfferingAsync(
                query.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);

        if (!isStaff)
        {
            return Failure(
                "materijal.pristup_odbijen",
                "Podatke materijala vidi samo nastavno osoblje izvođenja.");
        }

        // Isti redosled kao u RemoveMaterialSourceForm, da bi redni brojevi bili stabilni za isti sadržaj.
        var links = (await _links.ListByMaterialAsync(material.Id, cancellationToken))
            .OrderBy(l => l.Url.AbsoluteUri, StringComparer.OrdinalIgnoreCase)
            .ThenBy(l => l.Id)
            .Select(l => new MaterialDetailsLink(l.Id, l.Url.AbsoluteUri))
            .ToArray();

        var attachments = (await _attachments.ListByMaterialAsync(material.Id, cancellationToken))
            .OrderBy(a => a.OriginalFileName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.Id)
            .Select(a => new MaterialDetailsAttachment(a.Id, a.OriginalFileName, a.ContentType, a.SizeInBytes))
            .ToArray();

        return MaterialResult<StaffMaterialDetails>.Success(
            new StaffMaterialDetails(material, links, attachments));
    }

    private static MaterialResult<StaffMaterialDetails> Failure(string code, string message) =>
        MaterialResult<StaffMaterialDetails>.Failure(code, message, new StaffMaterialDetails());
}
