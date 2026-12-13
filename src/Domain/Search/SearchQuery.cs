using System.Diagnostics.CodeAnalysis;

namespace Domain.Search;

/// <summary>
/// Upit za pretragu sadržaja (ST-018, US-5): tekst, opciono izvođenje i vrste sadržaja.
/// Prazan upit se odbija pre bilo kakvog čitanja podataka.
/// Ne baca izuzetke: upit se pravi preko <see cref="TryCreate"/>, koji za neispravan
/// ulaz vraća false i razlog.
/// </summary>
public sealed class SearchQuery
{
    public string Text { get; }
    public Guid? OfferingId { get; }
    public IReadOnlySet<ContentType> Types { get; }

    private SearchQuery(string text, Guid? offeringId, IReadOnlySet<ContentType> types)
    {
        Text = text;
        OfferingId = offeringId;
        Types = types;
    }

    /// <summary>
    /// Pravi upit ako je ulaz ispravan. Bez zadatih vrsta traži se u svim vrstama.
    /// </summary>
    public static bool TryCreate(
        string? text,
        Guid? offeringId,
        IEnumerable<ContentType>? types,
        [NotNullWhen(true)] out SearchQuery? query,
        out string error)
    {
        query = null;

        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Upit za pretragu ne sme biti prazan.";
            return false;
        }

        if (offeringId == Guid.Empty)
        {
            error = "Izvođenje mora biti zadato ili izostavljeno.";
            return false;
        }

        var selected = (types ?? Array.Empty<ContentType>()).ToHashSet();
        if (selected.Any(t => !Enum.IsDefined(t)))
        {
            error = "Nepoznata vrsta sadržaja.";
            return false;
        }

        query = new SearchQuery(
            text.Trim(),
            offeringId,
            selected.Count == 0 ? Enum.GetValues<ContentType>().ToHashSet() : selected);
        error = string.Empty;
        return true;
    }

    public bool Includes(ContentType type) => Types.Contains(type);
}
