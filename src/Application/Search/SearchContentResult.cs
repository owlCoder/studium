namespace Application.Search;

/// <summary>
/// Ishod pretrage (ST-018, KT2 US-15). Neispravan upit ne baca izuzetak,
/// nego vraća razlog u <see cref="Error"/>. Ukupan broj pogodaka broji samo
/// stavke koje korisnik sme da vidi, pa ne otkriva da nacrt postoji.
/// Rezultati se vraćaju po stranama (sprint 3, US-05): <see cref="Items"/> je
/// tražena strana, a <see cref="TotalCount"/> broj pogodaka na svim stranama.
/// </summary>
public sealed class SearchContentResult
{
    public bool IsValid { get; }
    public string Error { get; }

    /// <summary>Rezultati tražene strane.</summary>
    public IReadOnlyList<SearchResultDto> Items { get; }

    /// <summary>Ukupan broj pogodaka koje korisnik sme da vidi, na svim stranama.</summary>
    public int TotalCount { get; }

    /// <summary>Broj tražene strane, od 1.</summary>
    public int Page { get; }

    /// <summary>Najviše rezultata na jednoj strani.</summary>
    public int PageSize { get; }

    /// <summary>Da li posle ove strane postoji još rezultata.</summary>
    public bool HasNextPage => (long)Page * PageSize < TotalCount;

    private SearchContentResult(
        bool isValid,
        string error,
        IReadOnlyList<SearchResultDto> items,
        int totalCount,
        int page,
        int pageSize)
    {
        IsValid = isValid;
        Error = error;
        Items = items ?? Array.Empty<SearchResultDto>();
        TotalCount = totalCount;
        Page = page;
        PageSize = pageSize;
    }

    public static SearchContentResult Found(
        IReadOnlyList<SearchResultDto> items,
        int totalCount,
        int page,
        int pageSize) =>
        new(true, string.Empty, items, totalCount, page, pageSize);

    public static SearchContentResult Invalid(string error) =>
        new(false, error, Array.Empty<SearchResultDto>(), 0, 0, 0);
}
