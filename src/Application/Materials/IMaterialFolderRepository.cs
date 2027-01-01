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
    /// zahteva ne mogu da naprave isti naziv ili isto mesto na istom nivou, a podfascikla ne može
    /// da ostane bez nadređene fascikle koju je istovremeni zahtev uklonio.
    /// Neuspeh (ništa se ne menja): <c>fascikla.duplikat</c> ako identifikator već postoji,
    /// <c>fascikla.nije_pronadjena</c> ako je nadređena fascikla zadata, a ne postoji,
    /// <c>fascikla.naziv_zauzet</c> ili <c>fascikla.redosled_zauzet</c> ako na istom nivou već postoji
    /// fascikla sa tim nazivom ili mestom, <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<Unit>> AddAsync(
        MaterialFolder folder,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vraća fasciklu po identifikatoru (ST-010, preimenovanje foldera).
    /// Neuspeh (vrednost je prazna fascikla bez identifikatora): <c>fascikla.nije_pronadjena</c>
    /// ako ne postoji, <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<MaterialFolder>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Menja naziv fascikle i vraća izmenjenu fasciklu (ST-010, preimenovanje foldera). Provera da naziv nije
    /// zauzet i izmena su jedna nedeljiva operacija, kao kod <see cref="AddAsync"/>, pa dve
    /// istovremene izmene ne mogu da naprave isti naziv na istom nivou. Sama fascikla se pri
    /// proveri zanemaruje, pa promena samo velikih i malih slova ili ponovljen isti naziv nisu sukob.
    /// Menja se samo naziv: identifikator, izvođenje, nadređena fascikla i redosled ostaju isti.
    /// Neuspeh (ništa se ne menja, vrednost je prazna fascikla): <c>fascikla.nije_pronadjena</c>,
    /// <c>fascikla.naziv_zauzet</c>, <c>zahtev.otkazan</c>.
    /// </summary>
    Task<MaterialResult<MaterialFolder>> RenameAsync(
        Guid id,
        string newName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Pomera fasciklu za jedno mesto na njenom nivou: zamenjuje mesta nje i susedne fascikle
    /// (ST-010, US-09). Izbor suseda i zamena su jedna nedeljiva operacija, pa dva istovremena
    /// zahteva ne mogu da ostave dve fascikle na istom mestu. Drugi nivoi se ne menjaju.
    /// Neuspeh (ništa se ne menja): <c>fascikla.nije_pronadjena</c>, <c>fascikla.na_granici_nivoa</c>
    /// ako je fascikla već prva (gore) ili poslednja (dole), <c>zahtev.otkazan</c>.
    /// </summary>
    Task<MaterialResult<Unit>> ReorderAsync(
        Guid id,
        ReorderDirection direction,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Premešta fasciklu, sa svim sadržajem, na kraj nivoa <paramref name="targetFolderId"/>
    /// (<see cref="MaterialFolder.RootId"/> = koren izvođenja) (ST-010, US-08).
    /// Provere i izmena su jedna nedeljiva operacija, pa ni dva istovremena premeštanja ne mogu
    /// da naprave ciklus. Ako je fascikla već na tom nivou, uspeh je i ništa se ne menja.
    /// Neuspeh (ništa se ne menja): <c>fascikla.nije_pronadjena</c> ako fascikla ne postoji ili
    /// odredište ne postoji na njenom izvođenju, <c>fascikla.ciklus</c> ako je odredište sama
    /// fascikla ili njen potomak, <c>fascikla.naziv_zauzet</c> ako na novom nivou već postoji
    /// fascikla sa tim nazivom, <c>zahtev.otkazan</c>.
    /// </summary>
    Task<MaterialResult<Unit>> MoveAsync(
        Guid id,
        Guid targetFolderId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Uklanja fasciklu (ST-010, US-10). Redosled ostalih fascikli na nivou se ne menja.
    /// Provera da nema podfascikli ni materijala i uklanjanje su jedna nedeljiva operacija, i u odnosu na
    /// <see cref="IMaterialRepository.AddAsync"/> i <see cref="IMaterialRepository.MoveAsync"/>, pa materijal
    /// ne može da ostane u uklonjenoj fascikli.
    /// Neuspeh (ništa se ne menja): <c>fascikla.nije_pronadjena</c> ako ne postoji (i kada ju je
    /// istovremeni zahtev već uklonio), <c>fascikla.nije_prazna</c> ako ima podfascikle
    /// ili materijale u bilo kom stanju objave,
    /// <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<Unit>> RemoveAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vraća fascikle jednog nivoa: istog izvođenja i iste nadređene fascikle
    /// (<see cref="MaterialFolder.RootId"/> = koren izvođenja). Redosled liste nije zagarantovan.
    /// Neuspeh (vrednost je prazna lista): <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<IReadOnlyList<MaterialFolder>>> ListByParentAsync(
        Guid courseOfferingId,
        Guid parentFolderId,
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
