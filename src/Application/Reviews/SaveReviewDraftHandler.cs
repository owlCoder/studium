using Domain.Reviews;

namespace Application.Reviews;

/// <summary>ST-014: čuvanje i izmena nacrta pregleda konkretne predaje.</summary>
public class SaveReviewDraftHandler
{
    private readonly IReviewRepository _repository;
    private readonly ReviewAccessGuard _access;

    public SaveReviewDraftHandler(IReviewRepository repository, ReviewAccessGuard access)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _access = access ?? throw new ArgumentNullException(nameof(access));
    }

    public async Task<ReviewCommandResult> HandleAsync(SaveReviewDraftCommand komanda, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(komanda);

        if (komanda.RadId == Guid.Empty
            || komanda.AutorId == Guid.Empty
            || string.IsNullOrWhiteSpace(komanda.Komentar))
        {
            return ReviewCommandResult.Invalid;
        }

        var access = await _access.CanReviewAsync(komanda.AutorId, komanda.RadId, cancellationToken);
        if (access != ReviewAccess.Allowed)
            return Map(access);

        var autorId = komanda.AutorId.ToString();
        var pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);

        if (pregled == null)
        {
            var novi = new PregledRada(komanda.RadId, komanda.Komentar, autorId, komanda.Outcome);
            if (await _repository.AddAsync(novi, cancellationToken))
                return ReviewCommandResult.Success;

            // Istovremeno je neko drugi napravio nacrt za isti rad: dalje važi
            // ista provera vlasništva kao za postojeći nacrt.
            pregled = await _repository.GetByRadIdAsync(komanda.RadId, cancellationToken);
            if (pregled == null)
                return ReviewCommandResult.NotFound;
        }

        if (pregled.AutorId != autorId)
            return ReviewCommandResult.Forbidden;

        // Stanje proverava samo domen: posebna provera ovde bi ostavila prozor u kome istovremena
        // objava prođe posle provere, pa bi izuzetak postao 500. Ovako je objavljen pregled uvek 409.
        try
        {
            pregled.AzurirajNacrt(komanda.Komentar, autorId, komanda.Outcome);
        }
        catch (InvalidOperationException)
        {
            return ReviewCommandResult.AlreadyPublished;
        }

        await _repository.UpdateAsync(pregled, cancellationToken);
        return ReviewCommandResult.Success;
    }

    internal static ReviewCommandResult Map(ReviewAccess access) => access switch
    {
        ReviewAccess.NotFound => ReviewCommandResult.NotFound,
        _ => ReviewCommandResult.Forbidden
    };
}
