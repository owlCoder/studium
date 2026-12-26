namespace Application.Materials;

/// <summary>
/// Port za fizičko skladištenje sadržaja priloga nastavnog materijala (ST-009, US-04).
/// Skladište ne zna za materijal, izvođenje ni prava pristupa; to proveravaju slučajevi upotrebe.
/// </summary>
public interface IAttachmentFileStorage
{
    /// <summary>
    /// Čuva ceo sadržaj toka i vraća ključ pod kojim je sadržaj sačuvan.
    /// Ključ generiše skladište; izvorni naziv datoteke se ne koristi kao putanja.
    /// Ako čuvanje ne uspe, vraća <c>prilog.cuvanje_neuspesno</c> (ili <c>zahtev.otkazan</c>)
    /// i u skladištu ne ostaje delimično zapisana datoteka. Kod neuspeha je ključ prazan string.
    /// </summary>
    Task<MaterialResult<string>> SaveAsync(Stream content, CancellationToken cancellationToken = default);

    /// <summary>
    /// Otvara sačuvani sadržaj za čitanje; pozivalac zatvara tok.
    /// Neuspeh (vrednost je <see cref="Stream.Null"/>): <c>prilog.sadrzaj_nedostaje</c> (pod ključem
    /// nema datoteke ili ključ nije u formatu koji skladište generiše), <c>zahtev.otkazan</c> i
    /// <c>prilog.citanje_neuspesno</c> (datoteka postoji, ali je disk ne da na čitanje).
    /// </summary>
    Task<MaterialResult<Stream>> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Briše sačuvani sadržaj (ST-009, US-06; koristiće ga i US-07 pri uklanjanju priloga).
    /// Uspeh nosi <c>true</c> ako je sadržaj obrisan, a <c>false</c> ako pod ključem nema sadržaja
    /// ili ključ nije u formatu koji skladište generiše. Ponovljeno brisanje nije greška.
    /// Ako brisanje ne uspe, vraća <c>prilog.cuvanje_neuspesno</c> (ili <c>zahtev.otkazan</c>).
    /// </summary>
    Task<MaterialResult<bool>> DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
