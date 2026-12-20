using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Port za čuvanje fascikli nastavnih materijala (ST-010).
/// Trajna implementacija (baza) dodaje se tek nakon ADR odluke o skladištu.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public interface IMaterialFolderRepository
{
    /// <summary>
    /// Dodaje novu fasciklu. Provera i upis su jedna nedeljiva operacija, pa dva istovremena
    /// zahteva ne mogu da naprave isti naziv ili isto mesto na istom nivou.
    /// Neuspeh (ništa se ne menja): <c>fascikla.duplikat</c> ako identifikator već postoji,
    /// <c>fascikla.naziv_zauzet</c> ili <c>fascikla.redosled_zauzet</c> ako na istom nivou već postoji
    /// fascikla sa tim nazivom ili mestom, <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<Unit>> AddAsync(
        MaterialFolder folder,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vraća fascikle jednog nivoa: istog izvođenja i iste nadređene fascikle
    /// (<c>null</c> = koren izvođenja). Redosled liste nije zagarantovan.
    /// Neuspeh (vrednost je prazna lista): <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<IReadOnlyList<MaterialFolder>>> ListByParentAsync(
        Guid courseOfferingId,
        Guid? parentFolderId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vraća sve fascikle jednog izvođenja, sa svih nivoa, jednim čitanjem.
    /// Redosled liste nije zagarantovan.
    /// Neuspeh (vrednost je prazna lista): <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<IReadOnlyList<MaterialFolder>>> ListByOfferingAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default);
}
