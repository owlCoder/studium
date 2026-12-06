using Domain.Reviews;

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

/// <summary>Ishod upita: pregled je vraćen samo kada je <see cref="Access"/> Allowed i pregled je objavljen.</summary>
public sealed record PublishedReviewResult(ReviewAccess Access, PublishedReviewDto? Review);

/// <summary>
/// ST-014: uvid u objavljen pregled. Vidi ga student vlasnik predaje i angažovano osoblje;
/// nacrt se nikome ne prikazuje kroz ovaj upit.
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

    public async Task<PublishedReviewResult> HandleAsync(GetPublishedReviewQuery upit, CancellationToken cancellationToken = default)
    {
        if (upit == null || upit.RadId == Guid.Empty || upit.KorisnikId == Guid.Empty)
            return new PublishedReviewResult(ReviewAccess.NotFound, null);

        var access = await _access.CanViewPublishedAsync(upit.KorisnikId, upit.RadId, cancellationToken);
        if (access != ReviewAccess.Allowed)
            return new PublishedReviewResult(access, null);

        var pregled = await _repository.GetByRadIdAsync(upit.RadId, cancellationToken);

        // Student ne sme da vidi nacrt, već isključivo objavljen pregled.
        if (pregled == null || pregled.State != ReviewState.Objavljen || !pregled.Outcome.HasValue)
            return new PublishedReviewResult(ReviewAccess.Allowed, null);

        return new PublishedReviewResult(ReviewAccess.Allowed, new PublishedReviewDto
        {
            RadId = pregled.RadId,
            Komentar = pregled.Komentar,
            Outcome = pregled.Outcome.Value,
            NoviRok = pregled.NoviRok,
            AutorId = pregled.AutorId
        });
    }
}
