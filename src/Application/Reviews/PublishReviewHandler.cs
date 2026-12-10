using Domain.Reviews;
using Domain.Reviews.Services;
using Domain.Results;

namespace Application.Reviews;

/// <summary>
/// ST-014: objava pregleda studentu; posle objave pregled se ne menja.
/// Ishod je <see cref="Result"/>; greške su u <see cref="ReviewErrors"/>.
/// </summary>
public class PublishReviewHandler
{
    private readonly IReviewRepository _repository;
    private readonly ReviewAccessGuard _access;

    public PublishReviewHandler(IReviewRepository repository, ReviewAccessGuard access)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _access = access ?? throw new ArgumentNullException(nameof(access));
    }

    public async Task<Result> HandleAsync(PublishReviewCommand? komanda, CancellationToken cancellationToken = default)
    {
        if (komanda is null
            || komanda.RadId == Guid.Empty
            || komanda.AutorId == Guid.Empty
            || !Enum.IsDefined(komanda.Outcome))
        {
            return Result.Failure(ReviewErrors.InvalidInput);
        }

        var access = await _access.CanReviewAsync(komanda.AutorId, komanda.RadId, cancellationToken);
        if (!access.IsSuccess)
            return access;

        var pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);
        if (pregled == null)
            return Result.Failure(ReviewErrors.NotFound);

        if (pregled.AutorId != komanda.AutorId.ToString())
            return Result.Failure(ReviewErrors.Forbidden);

        // Stanje i rok proverava samo domen (Objavi). Istovremena objava je mogla da prođe
        // posle provere stanja: tada je to konflikt (409), a ne neispravan rok (400).
        var objava = PregledRadaService.Objavi(pregled, komanda.Outcome, komanda.NoviRok);
        if (!objava.IsSuccess)
        {
            return pregled.State == ReviewState.Objavljen
                ? Result.Failure(ReviewErrors.AlreadyPublished)
                : objava;
        }

        return await _repository.UpdateAsync(pregled, cancellationToken);
    }
}
