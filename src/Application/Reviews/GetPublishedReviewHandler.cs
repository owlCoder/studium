using Domain.Reviews;
using Domain.Results;

namespace Application.Reviews;

public class GetPublishedReviewQuery
{
    /// <summary>ID predaje na koju se pregled odnosi.</summary>
    public Guid RadId { get; set; }
    /// <summary>Prijavljeni korisnik iz sesije.</summary>
    public Guid KorisnikId { get; set; }
}

public class PublishedReviewDto
{
    public Guid RadId { get; set; }
    public string Komentar { get; set; } = string.Empty;
    public ReviewOutcome Outcome { get; set; }
    public DateTime? NoviRok { get; set; }
    public string AutorId { get; set; } = string.Empty;
}

/// <summary>
/// ST-014: uvid u objavljen pregled. Vidi ga student vlasnik predaje i angažovano osoblje;
/// nacrt se nikome ne prikazuje kroz ovaj upit. Bez prava: <see cref="ReviewErrors.NotFound"/> ili
/// <see cref="ReviewErrors.Forbidden"/>; postoji samo nacrt ili ništa: <see cref="ReviewErrors.NotPublished"/>.
/// </summary>
public class GetPublishedReviewHandler
{
    private readonly IReviewRepository _repository;
    private readonly ReviewAccessGuard _access;

    public GetPublishedReviewHandler(IReviewRepository repository, ReviewAccessGuard access)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _access = access ?? throw new ArgumentNullException(nameof(access));
    }

    public async Task<Result<PublishedReviewDto>> HandleAsync(GetPublishedReviewQuery? upit, CancellationToken cancellationToken = default)
    {
        if (upit == null || upit.RadId == Guid.Empty || upit.KorisnikId == Guid.Empty)
            return Result<PublishedReviewDto>.Failure(ReviewErrors.NotFound);

        var access = await _access.CanViewPublishedAsync(upit.KorisnikId, upit.RadId, cancellationToken);
        if (!access.IsSuccess)
            return Result<PublishedReviewDto>.Failure(access.Error);

        var pregled = await _repository.GetByRadIdAsync(upit.RadId, cancellationToken);

        // Student ne sme da vidi nacrt, već isključivo objavljen pregled.
        if (pregled == null || pregled.State != ReviewState.Objavljen || !pregled.Outcome.HasValue)
            return Result<PublishedReviewDto>.Failure(ReviewErrors.NotPublished);

        return Result<PublishedReviewDto>.Success(new PublishedReviewDto
        {
            RadId = pregled.RadId,
            Komentar = pregled.Komentar,
            Outcome = pregled.Outcome.Value,
            NoviRok = pregled.NoviRok,
            AutorId = pregled.AutorId
        });
    }
}
