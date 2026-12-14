using Application.Access;
using Domain.Notifications;

namespace Application.Notifications;

/// <summary>
/// Stanje izvora na koji obaveštenje upućuje (ST-017, KT2 US-07):
/// kom izvođenju pripada i da li je objavljen, nacrt ili povučen.
/// </summary>
public sealed record SourceState(Guid OfferingId, ContentState State);

/// <summary>
/// Port za čitanje stanja izvora obaveštenja (ST-017, KT2 US-07).
/// Application ne zna gde su materijali i zadaci; to zna adapter u Infrastructure sloju.
/// </summary>
public interface ISourceStateReader
{
    /// <summary>
    /// Vraća stanje izvora, ili null ako izvor više ne postoji.
    /// </summary>
    Task<SourceState?> GetAsync(
        SourceReference source,
        CancellationToken cancellationToken = default);
}
