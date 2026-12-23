using System.Collections.Concurrent;
using Application.Materials;
using Domain.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Memorijski adapter za spoljne veze materijala (ST-009, US-03); nema trajnog čuvanja podataka.
/// Služi do uvođenja baze (zahteva ADR, videti docs/architecture.md i ADR-0003).
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class InMemoryMaterialExternalLinkRepository : IMaterialExternalLinkRepository
{
    private readonly ConcurrentDictionary<Guid, MaterialExternalLink> _links = new();

    public Task<MaterialResult<Unit>> AddAsync(MaterialExternalLink link, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(
                MaterialResult<Unit>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Unit()));
        }

        if (!_links.TryAdd(link.Id, link))
        {
            return Task.FromResult(MaterialResult<Unit>.Failure(
                "veza.duplikat",
                $"Veza sa identifikatorom '{link.Id}' već postoji.",
                new Unit()));
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    public Task<IReadOnlyList<MaterialExternalLink>> ListByMaterialAsync(
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MaterialExternalLink> result = _links.Values
            .Where(l => l.MaterialId == materialId)
            .ToArray();

        return Task.FromResult(result);
    }

    public Task<MaterialResult<MaterialExternalLink>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(MaterialResult<MaterialExternalLink>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", new MaterialExternalLink()));
        }

        if (!_links.TryGetValue(id, out var link))
        {
            return Task.FromResult(MaterialResult<MaterialExternalLink>.Failure(
                "veza.nije_pronadjena", "Veza ne postoji.", new MaterialExternalLink()));
        }

        return Task.FromResult(MaterialResult<MaterialExternalLink>.Success(link));
    }

    public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_links.TryRemove(id, out _));
    }
}
