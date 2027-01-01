using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Port za čuvanje nastavnih materijala (ST-009).
/// Trajna implementacija (baza) dodaje se tek nakon ADR odluke o skladištu.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// Izmena učitanog ili dodatog materijala važi tek posle uspešnog <see cref="UpdateAsync"/>; do tada
/// sačuvan materijal ostaje isti. To važi za svaku implementaciju, i memorijsku i buduću sa bazom.
/// Čuva se samo izmena poslednje sačuvane verzije (<see cref="Material.Version"/>), pa istovremeni
/// zahtevi ne mogu da ponište izmene jedan drugom.
/// </summary>
public interface IMaterialRepository
{
    /// <summary>
    /// Dodaje novi materijal na poslednje mesto u njegovoj fascikli (ST-010, US-09).
    /// Provera fascikle, izbor mesta i upis su jedna nedeljiva operacija (ST-010, US-10).
    /// Prosleđeni materijal se ne menja.
    /// Neuspeh (ništa se ne menja): <c>materijal.duplikat</c> ako materijal sa istim identifikatorom
    /// već postoji, <c>fascikla.nije_pronadjena</c> ako fascikla materijala ne postoji na njegovom
    /// izvođenju, <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<Unit>> AddAsync(
        Material material,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vraća materijal. Neuspeh (vrednost je prazan materijal): <c>materijal.nije_pronadjen</c>
    /// ako materijal ne postoji, <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<Material>> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Čuva izmene postojećeg materijala (ST-009, US-02) i povećava broj sačuvane verzije.
    /// Prosleđeni materijal zadržava staru verziju, pa se pre sledeće izmene ponovo učitava.
    /// Neuspeh: <c>materijal.nije_pronadjen</c> ako materijal ne postoji (ništa se ne dodaje),
    /// <c>materijal.zastarela_verzija</c> ako je materijal sačuvan posle učitavanja ove kopije
    /// (ranija izmena ostaje), <c>fascikla.nije_pronadjena</c> ako fascikla materijala ne postoji na
    /// njegovom izvođenju, <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// Za promenu fascikle koristi se <see cref="MoveAsync"/>, a za promenu mesta <see cref="ReorderAsync"/>:
    /// <see cref="Material.SortOrder"/> prosleđenog materijala se ne čuva.
    /// </summary>
    Task<MaterialResult<Unit>> UpdateAsync(
        Material material,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Premešta učitan materijal u fasciklu <paramref name="targetFolderId"/>
    /// (<see cref="MaterialFolder.RootId"/> = koren izvođenja) (ST-010, US-06).
    /// Provera odredišta i izmena su jedna nedeljiva operacija, pa odredište ne može da bude uklonjeno
    /// između njih. Materijal dobija poslednje mesto na novom nivou, a u istoj fascikli zadržava svoje (US-09).
    /// Prosleđeni materijal se ne menja. Verzija i neuspesi su isti kao kod
    /// <see cref="UpdateAsync"/>.
    /// </summary>
    Task<MaterialResult<Unit>> MoveAsync(
        Material material,
        Guid targetFolderId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Pomera materijal za jedno mesto gore ili dole u njegovoj fascikli (ST-010, US-09).
    /// Izbor susednog materijala i zamena mesta su jedna nedeljiva operacija. Povećava se verzija oba
    /// materijala, da kopija učitana pre pomeranja ne bi bila sačuvana preko njega.
    /// Neuspeh (ništa se ne menja): <c>materijal.nije_pronadjen</c>, <c>materijal.na_granici_nivoa</c>
    /// ako je materijal već prvi (gore) ili poslednji (dole), <c>zahtev.otkazan</c>.
    /// </summary>
    Task<MaterialResult<Unit>> ReorderAsync(
        Guid id,
        ReorderDirection direction,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vraća sve materijale jednog izvođenja predmeta, u svim stanjima objave (ST-009, US-10).
    /// Filtriranje po stanju i proveru prava radi slučaj upotrebe. Redosled nije zagarantovan.
    /// Neuspeh (vrednost je prazna lista): <c>zahtev.otkazan</c> ako je zahtev otkazan.
    /// </summary>
    Task<MaterialResult<IReadOnlyList<Material>>> ListByOfferingAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default);
}
