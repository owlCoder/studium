using Application.Access;
using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev studenta za detalje materijala (ST-009, US-11).
/// </summary>
public sealed class GetMaterialDetailsQuery
{
    public GetMaterialDetailsQuery(Guid requestingUserId, Guid materialId)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
}

/// <summary>
/// Spoljna veza u detaljima materijala.
/// </summary>
public sealed class MaterialDetailsLink
{
    public MaterialDetailsLink(Guid id, string url)
    {
        Id = id;
        Url = url;
    }

    public Guid Id { get; }
    public string Url { get; }
}

/// <summary>
/// Prilog u detaljima materijala: izvorni naziv, tip i veličina (bez ključa skladišta).
/// </summary>
public sealed class MaterialDetailsAttachment
{
    public MaterialDetailsAttachment(Guid id, string originalFileName, string contentType, long sizeInBytes)
    {
        Id = id;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        SizeInBytes = sizeInBytes;
    }

    public Guid Id { get; }
    public string OriginalFileName { get; }
    public string ContentType { get; }
    public long SizeInBytes { get; }
}

/// <summary>
/// Detalji materijala koje vidi student: naziv, opis, spoljne veze i prilozi.
/// Prazan konstruktor pravi prazne detalje, koje rezultat nosi kod neuspeha (ADR-0005).
/// </summary>
public sealed class MaterialDetails
{
    public MaterialDetails()
        : this(
            Guid.Empty,
            string.Empty,
            string.Empty,
            Array.Empty<MaterialDetailsLink>(),
            Array.Empty<MaterialDetailsAttachment>())
    {
    }

    public MaterialDetails(
        Guid id,
        string name,
        string description,
        IReadOnlyList<MaterialDetailsLink> links,
        IReadOnlyList<MaterialDetailsAttachment> attachments)
    {
        Id = id;
        Name = name;
        Description = description;
        Links = links;
        Attachments = attachments;
    }

    public Guid Id { get; }
    public string Name { get; }
    public string Description { get; }
    public IReadOnlyList<MaterialDetailsLink> Links { get; }
    public IReadOnlyList<MaterialDetailsAttachment> Attachments { get; }
}

/// <summary>
/// Slučaj upotrebe: student otvara materijal i vidi opis, spoljne veze i listu priloga
/// (ST-009, US-11, stavka 1).
/// Pravilo dogovoreno sa US-12: student vidi materijal samo ako je aktivan student izvođenja
/// materijala (<see cref="IMembershipReader.IsActiveStudentAsync"/>) i ako je materijal objavljen.
/// Redosled je isti kao kod preuzimanja priloga (US-12): materijal mora postojati → korisnik mora
/// biti aktivan student izvođenja → materijal mora biti objavljen → čitaju se veze i prilozi.
/// Veze i prilozi se čitaju tek posle provere prava, pa korisnik bez prava ne saznaje šta postoji.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// NAPOMENA: prikaz tipa i veličine (stavka 2) i preuzimanje priloga (stavka 3) nisu deo ovog koraka.
/// </summary>
public sealed class GetMaterialDetailsHandler
{
    private readonly IMaterialRepository _materials;
    private readonly IMaterialExternalLinkRepository _links;
    private readonly IMaterialAttachmentRepository _attachments;
    private readonly IMembershipReader _memberships;

    public GetMaterialDetailsHandler(
        IMaterialRepository materials,
        IMaterialExternalLinkRepository links,
        IMaterialAttachmentRepository attachments,
        IMembershipReader memberships)
    {
        _materials = materials;
        _links = links;
        _attachments = attachments;
        _memberships = memberships;
    }

    /// <summary>
    /// Vraća detalje objavljenog materijala. Neuspeh (vrednost su prazni detalji):
    /// <c>zahtev.otkazan</c> (proverava se pre svega ostalog),
    /// <c>materijal.nije_pronadjen</c> (materijal ne postoji ili nije objavljen; student ne saznaje
    /// da neobjavljen materijal postoji), <c>materijal.pristup_odbijen</c> (korisnik nije zadat ili
    /// nije aktivan student izvođenja materijala).
    /// </summary>
    public async Task<MaterialResult<MaterialDetails>> HandleAsync(
        GetMaterialDetailsQuery query,
        CancellationToken cancellationToken = default)
    {
        // Otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup (isto kao US-10).
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        var foundMaterial = await _materials.GetByIdAsync(query.MaterialId, cancellationToken);
        if (foundMaterial.IsFailure && foundMaterial.Error.Code != "materijal.nije_pronadjen")
            return Failure(foundMaterial.Error.Code, foundMaterial.Error.Message);

        if (foundMaterial.IsFailure)
            return NotFound();

        var material = foundMaterial.Value;

        var isActiveStudent = query.RequestingUserId != Guid.Empty
            && await _memberships.IsActiveStudentAsync(
                query.RequestingUserId,
                material.CourseOfferingId,
                cancellationToken);
        if (!isActiveStudent)
        {
            return Failure(
                "materijal.pristup_odbijen",
                "Materijal mogu da otvore samo studenti upisani na izvođenje predmeta.");
        }

        // Isto pravilo vidljivosti kao u US-10 i US-12 (MaterialVisibility): nacrt i povučen
        // materijal su za studenta kao da ne postoje.
        if (!material.PublicationState.IsVisibleToStudents())
            return NotFound();

        var links = (await _links.ListByMaterialAsync(material.Id, cancellationToken))
            .Where(l => l.MaterialId == material.Id)
            .OrderBy(l => l.Url.AbsoluteUri, StringComparer.Ordinal)
            .Select(l => new MaterialDetailsLink(l.Id, l.Url.AbsoluteUri))
            .ToArray();

        var attachments = (await _attachments.ListByMaterialAsync(material.Id, cancellationToken))
            .Where(a => a.MaterialId == material.Id)
            .OrderBy(a => a.OriginalFileName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.Id)
            .Select(a => new MaterialDetailsAttachment(a.Id, a.OriginalFileName, a.ContentType, a.SizeInBytes))
            .ToArray();

        return MaterialResult<MaterialDetails>.Success(
            new MaterialDetails(material.Id, material.Name, material.Description, links, attachments));
    }

    // Nepostojeći i neobjavljen materijal daju potpuno istu grešku.
    private static MaterialResult<MaterialDetails> NotFound() =>
        Failure("materijal.nije_pronadjen", "Materijal ne postoji.");

    private static MaterialResult<MaterialDetails> Failure(string code, string message) =>
        MaterialResult<MaterialDetails>.Failure(code, message, new MaterialDetails());
}
