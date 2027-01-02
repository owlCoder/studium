namespace Application.Academic;

/// <summary>
/// Ugovor koji ST-004 nudi drugim delovima sistema (npr. ST-007 pregled korisnika):
/// stanje izvođenja i da li je arhivirano.
/// Nikad ne vraća null i ne baca izuzetak: izvođenje koje ne postoji jednostavno nije u listi.
/// </summary>
public interface IOfferingStatusReader
{
    /// <summary>
    /// Vraća stanje za svako traženo izvođenje koje postoji.
    /// Nepostojeća izvođenja se preskaču. Ako nijedno ne postoji, vraća praznu listu.
    /// </summary>
    Task<IReadOnlyList<OfferingStatus>> ListStatusesAsync(
        IReadOnlyCollection<Guid> offeringIds,
        CancellationToken cancellationToken = default);
}
