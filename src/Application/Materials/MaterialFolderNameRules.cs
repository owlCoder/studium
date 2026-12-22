namespace Application.Materials;

/// <summary>
/// Pravilo za naziv fascikle (ST-010): naziv je obavezan, a razmaci se ne računaju.
/// Jedno mesto za pravilo koje važi za kreiranje i za preimenovanje (US-01, US-03), pa handler
/// i konzolna forma ne ponavljaju isti uslov ni isti tekst poruke.
/// Jedinstvenost naziva na nivou nije ovde: to zavisi od stanja skladišta, pa je proverava
/// <see cref="IMaterialFolderRepository"/> nedeljivo sa upisom.
/// </summary>
public static class MaterialFolderNameRules
{
    public const string RequiredCode = "fascikla.validacija";
    public const string RequiredMessage = "Naziv fascikle je obavezan.";

    /// <summary>
    /// Uspeh ako naziv ima bar jedan znak koji nije razmak, inače <c>fascikla.validacija</c>.
    /// </summary>
    public static MaterialResult<Unit> Validate(string? name) =>
        string.IsNullOrWhiteSpace(name)
            ? MaterialResult<Unit>.Failure(RequiredCode, RequiredMessage, new Unit())
            : MaterialResult<Unit>.Success(new Unit());
}
