namespace Domain.Materials;

/// <summary>
/// Tematska celina ili fascikla za grupisanje nastavnih materijala na konkretnom
/// izvođenju predmeta (ST-010, US-01).
/// Obuhvata naziv, izvođenje, nadređenu fasciklu i redosled na svom nivou.
/// Model ne proverava podatke (ADR-0005): obavezan naziv, nadređenu fasciklu i pravo
/// korisnika proverava handler (Application) pre nego što napravi fasciklu.
/// </summary>
public sealed class MaterialFolder
{
    /// <summary>
    /// Oznaka korena izvođenja tamo gde se očekuje identifikator fascikle (nadređena fascikla,
    /// fascikla materijala, odredište premeštanja). Koren nije fascikla: uvek postoji i ne čuva se
    /// u skladištu, pa se njegovo postojanje ne proverava.
    /// </summary>
    public static readonly Guid RootId = Guid.Empty;

    public Guid Id { get; }

    /// <summary>
    /// Identifikator izvođenja predmeta (ne kataloškog predmeta).
    /// </summary>
    public Guid CourseOfferingId { get; }

    /// <summary>
    /// Identifikator nadređene fascikle.
    /// <see cref="RootId"/> znači da je fascikla u korenu izvođenja.
    /// </summary>
    public Guid ParentFolderId { get; }

    public string Name { get; } = string.Empty;

    /// <summary>
    /// Redosled među fasciklama istog nivoa (isto izvođenje i ista nadređena fascikla).
    /// Počinje od 0; fascikla sa manjim brojem prikazuje se pre.
    /// </summary>
    public int SortOrder { get; }

    /// <summary>
    /// Prazna fascikla, za vrednost <c>fallback</c> kod neuspešnog <c>MaterialResult</c> (ADR-0005).
    /// Nije prava fascikla: nema identifikator ni izvođenje.
    /// </summary>
    public MaterialFolder() { }

    /// <summary>
    /// Pravi fasciklu od već proverenih podataka. Naziv se čuva bez okolnih razmaka.
    /// </summary>
    public MaterialFolder(
        Guid id,
        Guid courseOfferingId,
        Guid parentFolderId,
        string name,
        int sortOrder)
    {
        Id = id;
        CourseOfferingId = courseOfferingId;
        ParentFolderId = parentFolderId;
        Name = name.Trim();
        SortOrder = sortOrder;
    }

    /// <summary>
    /// Vraća fasciklu sa novim nazivom (ST-010, preimenovanje foldera). Model je nepromenljiv, pa se pravi nova
    /// vrednost; identifikator, izvođenje, nadređena fascikla i redosled ostaju isti, zato veze
    /// ka fascikli (podfascikle, materijali) ostaju ispravne. Naziv se ne proverava (ADR-0005):
    /// to radi handler.
    /// </summary>
    public MaterialFolder Renamed(string name) =>
        new(Id, CourseOfferingId, ParentFolderId, name, SortOrder);

    /// <summary>
    /// Vraća fasciklu sa novim mestom na istom nivou (ST-010, US-09). Kao i kod
    /// <see cref="Renamed"/>, pravi se nova vrednost, a sve ostalo ostaje isto.
    /// Da je mesto slobodno obezbeđuje skladište.
    /// </summary>
    public MaterialFolder Reordered(int sortOrder) =>
        new(Id, CourseOfferingId, ParentFolderId, Name, sortOrder);

    /// <summary>
    /// Vraća fasciklu sa novom nadređenom fasciklom i mestom na novom nivou (ST-010, US-08).
    /// Identifikator ostaje isti, pa podfascikle i materijali idu zajedno sa fasciklom.
    /// Da je premeštanje dozvoljeno proverava skladište (<see cref="MaterialFolderHierarchy"/>).
    /// </summary>
    public MaterialFolder MovedTo(Guid parentFolderId, int sortOrder) =>
        new(Id, CourseOfferingId, parentFolderId, Name, sortOrder);

    /// <summary>
    /// Da li fascikla ima zadati naziv. Okolni razmaci i razlika velikih i malih slova
    /// se zanemaruju, pa su „Vežbe” i „ vežbe ” isti naziv.
    /// </summary>
    public bool HasName(string name) =>
        string.Equals(Name, name.Trim(), StringComparison.OrdinalIgnoreCase);
}
