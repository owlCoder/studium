using Application.Reviews;
using Domain.Reviews;
using Domain.Results;

namespace Infrastructure.Reviews;

/// <summary>
/// Memorijsko skladište pregleda. Registrovano je kao singleton, pa je svaki pristup
/// zaključan, a dodavanje je atomsko: za jedan rad (RadId) postoji najviše jedan pregled.
/// Pregledi su indeksirani po RadId i po Id, pa je čitanje stanja za ST-013 (jedno čitanje
/// po predaji) O(1) po predaji, nezavisno od broja pregleda na drugim zadacima.
/// </summary>
public class InMemoryReviewRepository : IReviewRepository
{
    private readonly Dictionary<Guid, PregledRada> _poRadu = new();
    private readonly Dictionary<Guid, PregledRada> _poId = new();
    private readonly object _lock = new();

    public Task<PregledRada?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_lock)
            return Task.FromResult(_poId.GetValueOrDefault(id));
    }

    public Task<PregledRada?> GetByRadIdAsync(Guid radId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
            return Task.FromResult(_poRadu.GetValueOrDefault(radId));
    }

    public Task<IReadOnlyList<PregledRada>> GetAllByRadIdAsync(Guid radId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<PregledRada> result = _poRadu.TryGetValue(radId, out var pregled)
                ? new[] { pregled }
                : Array.Empty<PregledRada>();
            return Task.FromResult(result);
        }
    }

    public Task<Result> AddAsync(PregledRada pregled, CancellationToken cancellationToken = default)
    {
        if (pregled is null)
            return Task.FromResult(Result.Failure(ReviewErrors.InvalidInput));

        lock (_lock)
        {
            // Provera i dodavanje pod istim zaključavanjem: dva istovremena čuvanja
            // ne mogu oba da naprave pregled za isti rad.
            if (!_poRadu.TryAdd(pregled.RadId, pregled))
                return Task.FromResult(Result.Failure(ReviewErrors.AlreadyExists));

            _poId[pregled.Id] = pregled;
            return Task.FromResult(Result.Success());
        }
    }

    public Task<Result> UpdateAsync(PregledRada pregled, CancellationToken cancellationToken = default)
    {
        if (pregled is null)
            return Task.FromResult(Result.Failure(ReviewErrors.InvalidInput));

        lock (_lock)
        {
            // Menja se samo postojeći pregled; RadId pregleda je nepromenljiv.
            if (!_poId.ContainsKey(pregled.Id))
                return Task.FromResult(Result.Failure(ReviewErrors.NotFound));

            _poId[pregled.Id] = pregled;
            _poRadu[pregled.RadId] = pregled;
            return Task.FromResult(Result.Success());
        }
    }
}
