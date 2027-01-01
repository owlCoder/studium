namespace Domain.Materials;

/// <summary>
/// Nastavni materijal vezan za konkretno izvođenje predmeta (ST-009).
/// Obuhvata naziv, opis, izvođenje i stanje objave. Prilozi i spoljne veze
/// nisu deo ovog modela; objava (US-08) je prelaz nacrt → objavljen,
/// povlačenje (US-09) prelaz objavljen → povučen, a povučen materijal
/// se može ponovo objaviti (US-09).
/// Po ADR-0005 model ne prijavljuje greške izuzecima: Domain ne sme da zavisi od Application,
/// pa ne može da vrati <c>MaterialResult</c>. Zato pravila proveravaju handleri
/// (Application) pre nego što pozovu model, a model samo dodeljuje i menja stanje.
/// </summary>
public sealed class Material
{
    public Guid Id { get; }

    /// <summary>
    /// Identifikator izvođenja predmeta (ne kataloškog predmeta).
    /// </summary>
    public Guid CourseOfferingId { get; }

    /// <summary>
    /// Identifikator fascikle u kojoj je materijal (ST-010, US-05).
    /// <see cref="MaterialFolder.RootId"/> znači da je materijal u korenu izvođenja.
    /// Menja se samo premeštanjem (<see cref="MoveToFolder"/>, US-06).
    /// </summary>
    public Guid FolderId { get; private set; }

    /// <summary>
    /// Mesto među materijalima istog nivoa (isto izvođenje i ista fascikla), odvojeno od redosleda
    /// fascikli (ST-010, US-09). Dodeljuje ga skladište, nedeljivo sa upisom; u brojevima smeju da
    /// postoje rupe. Nov materijal ima 0 dok se ne sačuva.
    /// </summary>
    public int SortOrder { get; private set; }

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public MaterialPublicationState PublicationState { get; private set; }

    /// <summary>
    /// Vreme poslednje uspešne izmene naziva ili opisa (ST-009, US-02), u UTC.
    /// <c>null</c> znači da materijal nije menjan od kreiranja.
    /// </summary>
    public DateTimeOffset? LastModifiedAt { get; private set; }

    /// <summary>
    /// Broj sačuvane verzije: 0 za nov materijal, a skladište ga povećava pri svakom čuvanju izmene.
    /// Po njemu skladište prepoznaje kopiju koja je u međuvremenu zastarela, pa je odbija umesto
    /// da pregazi tuđu izmenu. Izmene modela (npr. <see cref="Publish"/>) ga ne menjaju.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>
    /// Prazan materijal, za vrednost <c>fallback</c> kod neuspešnog <c>MaterialResult</c> (ADR-0005).
    /// Nije pravi materijal: nema identifikator ni izvođenje.
    /// </summary>
    public Material() { }

    /// <summary>
    /// Novi materijal je uvek nacrt. Pravila (identifikator, izvođenje i naziv su obavezni)
    /// proverava <c>CreateMaterialHandler</c> pre poziva (ADR-0005).
    /// </summary>
    /// <param name="folderId">Fascikla materijala; podrazumevano je koren izvođenja, <see cref="MaterialFolder.RootId"/> (ST-010, US-05).</param>
    public Material(Guid id, Guid courseOfferingId, string name, string description, Guid folderId = default)
    {
        Id = id;
        CourseOfferingId = courseOfferingId;
        FolderId = folderId;
        Name = name.Trim();
        Description = description.Trim();
        PublicationState = MaterialPublicationState.Draft;
    }

    /// <summary>
    /// Izmena naziva i opisa postojećeg materijala (ST-009, US-02).
    /// Naziv i opis se skraćuju za razmake, a vreme se čuva u UTC.
    /// Pravila (naziv je obavezan, vreme mora biti zadato) proverava
    /// <c>UpdateMaterialDetailsHandler</c> pre poziva, pa neuspela izmena ne menja ništa.
    /// </summary>
    /// <param name="modifiedAt">Trenutak izmene; zadaje ga pozivalac (izvor vremena).</param>
    public void UpdateDetails(string name, string description, DateTimeOffset modifiedAt)
    {
        Name = name.Trim();
        Description = description.Trim();
        LastModifiedAt = modifiedAt.ToUniversalTime();
    }

    /// <summary>
    /// Objava materijala (ST-009, US-08): stanje postaje objavljen.
    /// Da je materijal nacrt ili povučen (US-09: ponovna objava), da prilozi imaju datoteke,
    /// kao i pravo korisnika, proverava <c>PublishMaterialHandler</c> pre poziva
    /// (kod greške <c>materijal.nije_nacrt</c>).
    /// </summary>
    public void Publish() => PublicationState = MaterialPublicationState.Published;

    /// <summary>
    /// Povlačenje materijala (ST-009, US-09): stanje postaje povučen.
    /// Materijal se ne briše — naziv, opis, prilozi i veze ostaju sačuvani.
    /// Da je materijal objavljen, kao i pravo korisnika, proverava <c>WithdrawMaterialHandler</c>
    /// pre poziva (kod greške <c>materijal.nije_objavljen</c>).
    /// </summary>
    public void Withdraw() => PublicationState = MaterialPublicationState.Withdrawn;

    /// <summary>
    /// Premeštanje materijala u drugu fasciklu ili u koren izvođenja (ST-010, US-06).
    /// Menjaju se samo fascikla i mesto u njoj: identifikator, izvođenje, naziv, opis, stanje objave i vreme
    /// poslednje izmene ostaju isti, pa prilozi i spoljne veze (vezani za identifikator) ostaju
    /// uz materijal. Pravo korisnika proverava <c>MoveMaterialToFolderHandler</c>, a postojanje
    /// fascikle skladište, nedeljivo sa izmenom (ADR-0005).
    /// </summary>
    /// <param name="folderId">Odredišna fascikla; <see cref="MaterialFolder.RootId"/> znači koren izvođenja.</param>
    /// <param name="sortOrder">Mesto na novom nivou (US-09); bira ga skladište.</param>
    public void MoveToFolder(Guid folderId, int sortOrder)
    {
        FolderId = folderId;
        SortOrder = sortOrder;
    }

    /// <summary>
    /// Kopija na drugom mestu istog nivoa (ST-010, US-09); ostala polja, i verzija, ostaju ista.
    /// Da je mesto slobodno, obezbeđuje skladište zamenom sa susednim materijalom.
    /// </summary>
    public Material Reordered(int sortOrder)
    {
        var copy = Copy();
        copy.SortOrder = sortOrder;
        return copy;
    }

    /// <summary>
    /// Nezavisna kopija sa istim podacima i istim identifikatorom: izmena kopije ne menja original.
    /// Koristi je memorijsko skladište, da izmena važi tek posle uspešnog čuvanja.
    /// Plitka kopija je dovoljna jer su sva polja nepromenljive vrednosti.
    /// </summary>
    public Material Copy() => (Material)MemberwiseClone();

    /// <summary>
    /// Kopija sa sledećim brojem verzije (<see cref="Version"/>). Koristi je samo skladište pri čuvanju
    /// izmene; original zadržava svoju verziju, pa se za novu izmenu materijal ponovo učitava.
    /// </summary>
    public Material CopyWithNextVersion()
    {
        var copy = Copy();
        copy.Version++;
        return copy;
    }
}
