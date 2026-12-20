using Domain.Materials;

namespace Application.Materials;

/// <summary>Mesto materijala u strukturi: materijal je u zadatoj fascikli (ST-010).</summary>
public sealed record MaterialPlacement(Guid MaterialId, Guid FolderId);

/// <summary>Fascikle izvođenja i raspored materijala po njima, pre sastavljanja stabla (ST-010).</summary>
public sealed record MaterialStructureData(
    IReadOnlyList<MaterialFolder> Folders,
    IReadOnlyList<MaterialPlacement> Placements)
{
    /// <summary>Bez fascikli: svi materijali su u korenu.</summary>
    public static readonly MaterialStructureData Empty = new([], []);
}

/// <summary>
/// Port za čitanje strukture fascikli jednog izvođenja (ST-010, US-04).
/// Samo čita: kreiranje fascikle i smeštanje materijala su druge korisničke priče.
/// </summary>
public interface IMaterialStructureReader
{
    /// <summary>
    /// Vraća fascikle i raspored materijala. Materijal bez rasporeda je u korenu.
    /// Neuspeh (vrednost je prazna struktura): npr. <c>zahtev.otkazan</c>.
    /// </summary>
    Task<MaterialResult<MaterialStructureData>> GetByOfferingAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default);
}
