using Application.Notifications;
using Domain.Notifications;

namespace Infrastructure.Notifications;

/// <summary>
/// Adapter u memoriji za stanje izvora obaveštenja (ST-017, KT2 US-07).
/// Kada se uvede baza, zameniće ga adapter koji čita iz tabela izvora.
/// Ne baca izuzetke: nepoznat izvor vraća null.
/// </summary>
public sealed class InMemorySourceStateReader : ISourceStateReader
{
    private readonly Dictionary<SourceReference, SourceState> _states = new();
    private readonly object _sync = new();

    /// <summary>
    /// Upisuje ili menja stanje izvora (koristi se za demo podatke i testove).
    /// </summary>
    public void Set(SourceReference source, SourceState state)
    {
        lock (_sync)
        {
            _states[source] = state;
        }
    }

    public Task<SourceState?> GetAsync(
        SourceReference source,
        CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            return Task.FromResult<SourceState?>(_states.TryGetValue(source, out var state) ? state : null);
        }
    }
}
