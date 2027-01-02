using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Port za čuvanje spoljnih veza materijala (ST-009, US-03).
/// Obuhvata i operacije potrebne za uklanjanje veza (US-07), po istom obrascu
/// kao <see cref="IMaterialAttachmentRepository"/>.
/// Trajna implementacija (baza) dodaje se po ADR-0003, tabela <c>material_external_links</c>.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka i <c>null</c> (ADR-0005).
/// Uklanjanje zadržava postojeći potpis (vodič 4.2): veza koje nema daje <c>false</c>.
/// </summary>
public interface IMaterialExternalLinkRepository
{
    /// <summary>
    /// Dodaje novu vezu. Neuspeh: <c>veza.duplikat</c> ako veza sa istim identifikatorom
    /// već postoji (postojeća se ne menja), <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<Unit>> AddAsync(
        MaterialExternalLink link,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaterialExternalLink>> ListByMaterialAsync(
        Guid materialId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vraća vezu. Neuspeh (vrednost je prazna veza): <c>veza.nije_pronadjena</c> ako veza
    /// ne postoji, <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<MaterialExternalLink>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Uklanja vezu. Vraća <c>true</c> ako je veza uklonjena,
    /// a <c>false</c> ako je nije bilo (npr. već ju je uklonio drugi zahtev).
    /// </summary>
    Task<bool> RemoveAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
