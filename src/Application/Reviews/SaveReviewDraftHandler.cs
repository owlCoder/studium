using Domain.Reviews;
using Domain.Reviews.Services;
using Domain.Results;

namespace Application.Reviews;

/// <summary>
/// ST-014: čuvanje i izmena nacrta pregleda konkretne predaje.
/// Ishod je <see cref="Result"/>; greške su u <see cref="ReviewErrors"/>.
/// </summary>
public class SaveReviewDraftHandler
{
    private readonly IReviewRepository _repository;
    private readonly ReviewAccessGuard _access;

    public SaveReviewDraftHandler(IReviewRepository repository, ReviewAccessGuard access)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _access = access ?? throw new ArgumentNullException(nameof(access));
    }

    public async Task<Result> HandleAsync(SaveReviewDraftCommand? komanda, CancellationToken cancellationToken = default)
    {
        if (komanda is null
            || komanda.RadId == Guid.Empty
            || komanda.AutorId == Guid.Empty
            || string.IsNullOrWhiteSpace(komanda.Komentar))
        {
            return Result.Failure(ReviewErrors.InvalidInput);
        }

        var access = await _access.CanReviewAsync(komanda.AutorId, komanda.RadId, cancellationToken);
        if (!access.IsSuccess)
            return access;

        var autorId = komanda.AutorId.ToString();
        var pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);

        if (pregled == null)
        {
            var novi = new PregledRada(komanda.RadId, komanda.Komentar, autorId, komanda.Outcome);
            var dodat = await _repository.AddAsync(novi, cancellationToken);
            if (dodat.IsSuccess)
                return dodat;

            // Istovremeno je neko drugi napravio nacrt za isti rad: dalje važi
            // ista provera vlasništva kao za postojeći nacrt.
            pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);
            if (pregled == null)
                return Result.Failure(ReviewErrors.NotFound);
        }

        if (pregled.AutorId != autorId)
            return Result.Failure(ReviewErrors.Forbidden);

        // Stanje proverava samo domen: posebna provera ovde bi ostavila prozor u kome istovremena
        // objava prođe posle provere. Ovako je objavljen pregled uvek AlreadyPublished (409).
        var izmena = PregledRadaService.AzurirajNacrt(pregled, komanda.Komentar, autorId, komanda.Outcome);
        if (!izmena.IsSuccess)
            return izmena;

        return await _repository.UpdateAsync(pregled, cancellationToken);
    }
}
