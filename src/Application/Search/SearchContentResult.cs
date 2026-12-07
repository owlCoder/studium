namespace Application.Search;

/// <summary>
/// Ishod pretrage (ST-018, KT2 US-15). Neispravan upit ne baca izuzetak,
/// nego vraća razlog u <see cref="Error"/>. Ukupan broj pogodaka broji samo
/// stavke koje korisnik sme da vidi, pa ne otkriva da nacrt postoji.
/// </summary>
public sealed class SearchContentResult
{
    public bool IsValid { get; }
    public string Error { get; }
    public IReadOnlyList<SearchResultDto> Items { get; }
    public int TotalCount => Items.Count;

    private SearchContentResult(bool isValid, string error, IReadOnlyList<SearchResultDto> items)
    {
        IsValid = isValid;
        Error = error;
        Items = items;
    }

    public static SearchContentResult Found(IReadOnlyList<SearchResultDto> items) =>
        new(true, string.Empty, items);

    public static SearchContentResult Invalid(string error) =>
        new(false, error, Array.Empty<SearchResultDto>());
}
