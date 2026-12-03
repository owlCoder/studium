using System.Collections.Concurrent;
using Application.Materials;
using Domain.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Memorijski adapter za podatke o prilozima; nema trajnog čuvanja podataka.
/// Služi do uvođenja baze (zahteva ADR, videti docs/architecture.md).
/// </summary>
public sealed class InMemoryMaterialAttachmentRepository : IMaterialAttachmentRepository
{
    private readonly ConcurrentDictionary<Guid, MaterialAttachment> _attachments = new();

    public Task<MaterialResult<Unit>> AddAsync(MaterialAttachment attachment, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Cancelled(new Unit()));

        if (!_attachments.TryAdd(attachment.Id, attachment))
        {
            return Task.FromResult(MaterialResult<Unit>.Failure("prilog.duplikat", $"Prilog sa identifikatorom '{attachment.Id}' već postoji.", new Unit()));
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    public Task<IReadOnlyList<MaterialAttachment>> ListByMaterialAsync(
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<MaterialAttachment> result = _attachments.Values
            .Where(a => a.MaterialId == materialId)
            .ToArray();

        return Task.FromResult(result);
    }

    public Task<MaterialResult<MaterialAttachment>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Cancelled(new MaterialAttachment()));

        if(!_attachments.TryGetValue(id, out var attachment))
        {
            return Task.FromResult(MaterialResult<MaterialAttachment>.Failure("prilog.nije_pronadjen", "Prilog ne postoji.", new MaterialAttachment()));
        }

        return Task.FromResult(MaterialResult<MaterialAttachment>.Success(attachment));
    }

    public Task<MaterialResult<Unit>> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromResult(Cancelled(new Unit()));

        if(!_attachments.TryRemove(id, out _))
        {
            return Task.FromResult(MaterialResult<Unit>.Failure("prilog.nije_pronadjen", "Prilog ne postoji ili je već uklonjen.", new Unit()));
        }

        return Task.FromResult(MaterialResult<Unit>.Success(new Unit()));
    }

    private static MaterialResult<T> Cancelled<T>(T fallback) => MaterialResult<T>.Failure("zahtev.otkazan", "Zahtev je otkazan.", fallback);
}
