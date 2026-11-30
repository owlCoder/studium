namespace Domain.Materials;

/// <summary>
/// Nastavni materijal vezan za konkretno izvođenje predmeta (ST-009).
/// Obuhvata naziv, opis, izvođenje i stanje objave. Prilozi i spoljne veze
/// nisu deo ovog modela; objava (US-08) je prelaz nacrt → objavljen.
/// Po ADR-0005 model ne prijavljuje greške izuzecima: Domain ne sme da zavisi od Application,
/// pa ne može da vrati <c>MaterialResult</c>. Zato pravila proveravaju handleri
/// (Application) pre nego što pozovu model, a model samo dodeljuje i menja stanje.
/// Izuzetak su provere u konstruktoru sa parametrima: to je privremeni most M7 (ADR-0005)
/// dok se ne presele u <c>CreateMaterialHandler</c>.
/// </summary>
public sealed class Material
{
    public Guid Id { get; }

    /// <summary>
    /// Identifikator izvođenja predmeta (ne kataloškog predmeta).
    /// </summary>
    public Guid CourseOfferingId { get; }

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public MaterialPublicationState PublicationState { get; private set; }

    /// <summary>
    /// Vreme poslednje uspešne izmene naziva ili opisa (ST-009, US-02), u UTC.
    /// <c>null</c> znači da materijal nije menjan od kreiranja.
    /// </summary>
    public DateTimeOffset? LastModifiedAt { get; private set; }

    /// <summary>
    /// Prazan materijal, za vrednost <c>fallback</c> kod neuspešnog <c>MaterialResult</c> (ADR-0005).
    /// Nije pravi materijal: nema identifikator ni izvođenje.
    /// </summary>
    public Material() { }

    public Material(Guid id, Guid courseOfferingId, string name, string? description)
    {
        // TODO(ST-009 Result): privremeni most. Provere ostaju dok 7mariJa ne preseli
        // proveru identifikatora, izvođenja i naziva u CreateMaterialHandler (vodič, odeljak 5),
        // da nijedno pravilo ne nestane ni privremeno. Tada se ove tri provere brišu.
        if (id == Guid.Empty)
            throw new ArgumentException("Identifikator materijala mora biti zadat.", nameof(id));
        if (courseOfferingId == Guid.Empty)
            throw new ArgumentException("Izvođenje predmeta mora biti zadato.", nameof(courseOfferingId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Naziv materijala je obavezan.", nameof(name));

        Id = id;
        CourseOfferingId = courseOfferingId;
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        PublicationState = MaterialPublicationState.Draft;
    }

    /// <summary>
    /// Izmena naziva i opisa postojećeg materijala (ST-009, US-02).
    /// Naziv i opis se skraćuju za razmake, a vreme se čuva u UTC.
    /// Pravila (naziv je obavezan, vreme mora biti zadato) proverava
    /// <c>UpdateMaterialDetailsHandler</c> pre poziva, pa neuspela izmena ne menja ništa.
    /// </summary>
    /// <param name="modifiedAt">Trenutak izmene; zadaje ga pozivalac (izvor vremena).</param>
    public void UpdateDetails(string name, string? description, DateTimeOffset modifiedAt)
    {
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        LastModifiedAt = modifiedAt.ToUniversalTime();
    }

    /// <summary>
    /// Objava materijala (ST-009, US-08): stanje postaje objavljen.
    /// Da je materijal nacrt, kao i pravo korisnika, proverava <c>PublishMaterialHandler</c>
    /// pre poziva (kod greške <c>materijal.nije_nacrt</c>).
    /// </summary>
    public void Publish() => PublicationState = MaterialPublicationState.Published;
}
