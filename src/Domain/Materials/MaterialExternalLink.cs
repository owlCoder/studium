namespace Domain.Materials;

/// <summary>
/// Spoljna veza (URL) povezana sa nastavnim materijalom (ST-009, US-03).
/// Veza pripada tačno jednom materijalu i nasleđuje njegov kontekst izvođenja predmeta.
/// Model ne proverava podatke (ADR-0005): pravila adrese i obaveznih identifikatora
/// sprovodi <c>MaterialExternalLinkRules</c> u Application sloju, pre nego što se veza napravi.
/// Pravila o nazivu veze, broju veza po materijalu i ovlašćenju za dodavanje
/// nisu deo ovog modela i usaglašavaju se posebno.
/// </summary>
public sealed class MaterialExternalLink
{
    /// <summary>
    /// Adresa prazne veze (fallback); nikad nije adresa stvarne veze, jer pravila
    /// dozvoljavaju samo <c>http</c> i <c>https</c>.
    /// </summary>
    public static readonly Uri EmptyUrl = new("about:blank");

    public Guid Id { get; }

    /// <summary>
    /// Identifikator materijala kojem veza pripada.
    /// </summary>
    public Guid MaterialId { get; }

    /// <summary>
    /// Apsolutna adresa spoljnog resursa.
    /// </summary>
    public Uri Url { get; } = EmptyUrl;

    /// <summary>
    /// Prazna veza, koristi se kao fallback vrednost neuspelog rezultata.
    /// </summary>
    public MaterialExternalLink() { }

    /// <summary>
    /// Pravi vezu od već proverenih podataka. Adresa se čuva bez okolnih razmaka;
    /// ako nije apsolutna adresa ili nije zadata (<c>null</c>), čuva se <see cref="EmptyUrl"/>.
    /// </summary>
    public MaterialExternalLink(Guid id, Guid materialId, string? url)
    {
        Id = id;
        MaterialId = materialId;
        Url = Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var parsedUrl) ? parsedUrl : EmptyUrl;
    }
}
