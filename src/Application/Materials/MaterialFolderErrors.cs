namespace Application.Materials;

/// <summary>
/// Greške fascikli (ST-010) koje prijavljuju i slučaj upotrebe i <see cref="IMaterialFolderRepository"/>.
/// Jedno mesto za kod i poruku, pa korisnik dobija isti tekst bez obzira na to ko je grešku otkrio.
/// </summary>
public static class MaterialFolderErrors
{
    /// <summary>US-10: fascikla ima materijale (proverava handler) ili podfascikle (proverava repozitorijum).</summary>
    public const string NotEmptyCode = "fascikla.nije_prazna";
    public const string NotEmptyMessage =
        "Fascikla nije prazna. Prvo premestite materijale i uklonite podfascikle.";

    /// <summary>US-02: nadređena fascikla ne postoji ili je uklonjena pre upisa podfascikle.</summary>
    public const string ParentNotFoundCode = "fascikla.nije_pronadjena";
    public const string ParentNotFoundMessage = "Nadređena fascikla ne postoji.";
}
