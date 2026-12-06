using Domain.Reviews;

namespace Application.Reviews;

/// <summary>ST-014: objava pregleda studentu; posle objave pregled se ne menja.</summary>
public class PublishReviewHandler
{
    private readonly IReviewRepository _repository;
    private readonly ReviewAccessGuard _access;

    public PublishReviewHandler(IReviewRepository repository, ReviewAccessGuard access)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _access = access ?? throw new ArgumentNullException(nameof(access));
    }

    public async Task<ReviewCommandResult> HandleAsync(PublishReviewCommand komanda, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(komanda);

        if (komanda.RadId == Guid.Empty || komanda.AutorId == Guid.Empty || !Enum.IsDefined(komanda.Outcome))
            return ReviewCommandResult.Invalid;

        var access = await _access.CanReviewAsync(komanda.AutorId, komanda.RadId, cancellationToken);
        if (access != ReviewAccess.Allowed)
            return SaveReviewDraftHandler.Map(access);

        var pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);
        if (pregled == null)
            return ReviewCommandResult.NotFound;

        if (pregled.AutorId != komanda.AutorId.ToString())
            return ReviewCommandResult.Forbidden;

        // Stanje i rok proverava samo domen (Objavi); izuzetak se razvrstava po stanju posle pokušaja,
        // pa i istovremena objava daje 409, a ne 400.
        try
        {
            pregled.Objavi(komanda.Outcome, komanda.NoviRok);
        }
        catch (InvalidOperationException)
        {
            // Istovremena objava je mogla da prođe posle provere stanja: to je konflikt (409),
            // a ne neispravan rok (400).
            return pregled.State == ReviewState.Objavljen
                ? ReviewCommandResult.AlreadyPublished
                : ReviewCommandResult.Invalid;
        }

        await _repository.UpdateAsync(pregled, cancellationToken);
        return ReviewCommandResult.Success;
    }
}
