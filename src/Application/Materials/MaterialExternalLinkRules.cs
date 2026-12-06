using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Pravila spoljne veze materijala (ST-009, US-03), preseljena iz domenskog modela
/// <see cref="MaterialExternalLink"/> po ADR-0005. Koriste ih i
/// <see cref="AddMaterialExternalLinkHandler"/> i konzolno polje za unos veze,
/// pa se pravila ne dupliraju.
/// Adresa mora biti puna web adresa: šema <c>http</c> ili <c>https</c>, zatim <c>://</c> i host
/// (npr. <c>https://example.org/predavanje</c>). Neuspeh ima kod <c>veza.validacija</c>.
/// </summary>
public static class MaterialExternalLinkRules
{
    public const string ValidationCode = "veza.validacija";

    /// <summary>
    /// Proverava adresu veze i vraća je kao apsolutnu adresu, bez okolnih razmaka.
    /// </summary>
    public static MaterialResult<Uri> ValidateUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return InvalidUrl("Adresa veze je obavezna.");

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsedUrl))
            return InvalidUrl("Adresa veze mora biti puna adresa, npr. https://example.org/predavanje.");

        if (!IsWebAddress(parsedUrl))
            return InvalidUrl("Adresa veze mora počinjati sa http:// ili https:// i sadržati naziv sajta.");

        return MaterialResult<Uri>.Success(parsedUrl);
    }

    /// <summary>
    /// Proverava sve podatke veze (identifikator, materijal, adresa) i tek tada pravi vezu.
    /// Redosled provera je isti kao ranije u konstruktoru modela.
    /// </summary>
    public static MaterialResult<MaterialExternalLink> Create(Guid id, Guid materialId, string? url)
    {
        if (id == Guid.Empty)
            return InvalidLink("Identifikator veze mora biti zadat.");

        if (materialId == Guid.Empty)
            return InvalidLink("Materijal mora biti zadat.");

        var validUrl = ValidateUrl(url);
        if (validUrl.IsFailure)
            return InvalidLink(validUrl.Error.Message);

        return MaterialResult<MaterialExternalLink>.Success(
            new MaterialExternalLink(id, materialId, validUrl.Value.OriginalString));
    }

    private static bool IsWebAddress(Uri url) =>
        (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp)
        && !string.IsNullOrEmpty(url.Host);

    private static MaterialResult<Uri> InvalidUrl(string message) =>
        MaterialResult<Uri>.Failure(ValidationCode, message, MaterialExternalLink.EmptyUrl);

    private static MaterialResult<MaterialExternalLink> InvalidLink(string message) =>
        MaterialResult<MaterialExternalLink>.Failure(ValidationCode, message, new MaterialExternalLink());
}
