using Domain.Announcements;
using Domain.Common;

namespace Application.Announcements;

/// <summary>
/// Tabela obaveštenja (US-8.1). Ostale priče ST-008 (US-8.2–US-8.6) čitaju i pišu samo preko ovog porta.
/// Nepostojeće obaveštenje je prazan objekat (Id = Guid.Empty).
/// </summary>
public interface IAnnouncementRepository
{
    Task<Result> AddAsync(Announcement announcement, CancellationToken cancellationToken = default);

    Task<Announcement> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Announcement>> ListByOfferingAsync(Guid offeringId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Announcement>> ListAllAsync(CancellationToken cancellationToken = default);

    Task<Result> UpdateAsync(Announcement announcement, CancellationToken cancellationToken = default);
}
