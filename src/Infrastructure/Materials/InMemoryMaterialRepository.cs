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

    /// <summary>
    /// Čitanje iz memorije je trenutno, pa se otkazivanje ovde ne proverava:
    /// povratni tip <c>Material?</c> ne može da ga prijavi bez izuzetka, a <c>null</c>
    /// bi pogrešno značio „ne postoji”.
    /// </summary>
    public Task<Material?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _materials.TryGetValue(id, out var material);
        return Task.FromResult(material);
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
