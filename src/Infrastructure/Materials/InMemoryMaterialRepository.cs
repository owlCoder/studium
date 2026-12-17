using System.Collections.Concurrent;
using Application.Materials;
using Domain.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Memorijski adapter za materijale; nema trajnog čuvanja podataka.
/// Služi do uvođenja baze (zahteva ADR, videti docs/architecture.md).
/// Greške vraća kao <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005).
/// </summary>
public sealed class InMemoryMaterialRepository : IMaterialRepository
{
    private readonly ConcurrentDictionary<Guid, Material> _materials = new();

    public Task<MaterialResult<Unit>> AddAsync(Material material, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Cancelled());

        if (!_materials.TryAdd(material.Id, material))
        {
            return Task.FromResult(MaterialResult<Unit>.Failure(
                "materijal.duplikat",
                $"Materijal sa identifikatorom '{material.Id}' već postoji.",
                new Unit()));
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    public Task<MaterialResult<Material>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(MaterialResult<Material>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Material()));

        if (!_materials.TryGetValue(id, out var material))
        {
            return Task.FromResult(MaterialResult<Material>.Failure(
                "materijal.nije_pronadjen",
                "Materijal ne postoji.",
                new Material()));
        }

        return Task.FromResult(MaterialResult<Material>.Success(material));
    }

    public Task<MaterialResult<IReadOnlyList<Material>>> ListByOfferingAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(MaterialResult<IReadOnlyList<Material>>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", Array.Empty<Material>()));
        }

        IReadOnlyList<Material> result = _materials.Values
            .Where(m => m.CourseOfferingId == courseOfferingId)
            .ToArray();

        return Task.FromResult(MaterialResult<IReadOnlyList<Material>>.Success(result));
    }

    public Task<MaterialResult<Unit>> UpdateAsync(Material material, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Cancelled());

        if (!_materials.TryGetValue(material.Id, out var existing)
            || !_materials.TryUpdate(material.Id, material, existing))
        {
            return Task.FromResult(MaterialResult<Unit>.Failure(
                "materijal.nije_pronadjen",
                $"Materijal sa identifikatorom '{material.Id}' ne postoji.",
                new Unit()));
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    private static MaterialResult<Unit> Cancelled() =>
        MaterialResult<Unit>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Unit());
}
