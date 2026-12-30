using Application.Announcements;
using Domain.Announcements;
using Domain.Common;

namespace Infrastructure.Announcements;

/// <summary>
/// Tabela obaveštenja u JSON fajlu (US-8.1), trajno: podaci ostaju i posle ponovnog pokretanja.
/// Pravila tabele: upisuje se samo ispravno obaveštenje (Validate), ID je jedinstven,
/// menja se samo postojeći red, ništa se ne briše. Izmena postaje vidljiva tek kad se upiše u fajl.
/// </summary>
public sealed class JsonAnnouncementRepository : IAnnouncementRepository
{
    private readonly object _gate = new();
    private readonly string _path;
    private readonly bool _canWrite;
    private List<Announcement> _rows;

    public JsonAnnouncementRepository(string path, IReadOnlyList<Announcement> seed)
    {
        var loaded = AnnouncementJsonFile.Load(path, seed);
        _path = path;
        _canWrite = loaded.CanWrite;
        _rows = loaded.Rows.ToList();
    }

    public Task<Result> AddAsync(Announcement announcement, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var valid = announcement.Validate();
            if (!valid.IsSuccess)
            {
                return Task.FromResult(valid);
            }
            if (_rows.Any(row => row.Id == announcement.Id))
            {
                return Task.FromResult(Result.Failure(AnnouncementRepositoryErrorCodes.AlreadyExists));
            }

            var next = _rows.ToList();
            next.Add(announcement);
            return Task.FromResult(Save(next));
        }
    }

    public Task<Announcement> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var index = _rows.FindIndex(row => row.Id == id);
            return Task.FromResult(index < 0 ? new Announcement() : _rows[index]);
        }
    }

    public Task<IReadOnlyList<Announcement>> ListByOfferingAsync(Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            IReadOnlyList<Announcement> rows = _rows.Where(row => row.OfferingId == offeringId).OrderBy(row => row.CreatedAt).ToArray();
            return Task.FromResult(rows);
        }
    }


    public Task<IReadOnlyList<Announcement>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            IReadOnlyList<Announcement> rows = _rows.OrderBy(row => row.CreatedAt).ToArray();
            return Task.FromResult(rows);
        }
    }

    public Task<Result> UpdateAsync(Announcement announcement, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            var valid = announcement.Validate();
            if (!valid.IsSuccess)
            {
                return Task.FromResult(valid);
            }

            var index = _rows.FindIndex(row => row.Id == announcement.Id);
            if (index < 0)
            {
                return Task.FromResult(Result.Failure(AnnouncementRepositoryErrorCodes.NotFound));
            }

            var next = _rows.ToList();
            next[index] = announcement;
            return Task.FromResult(Save(next));
        }
    }

    private Result Save(List<Announcement> next)
    {
        if (!_canWrite)
        {
            return Result.Failure(AnnouncementRepositoryErrorCodes.StorageUnavailable);
        }

        AnnouncementJsonFile.Write(_path, next);
        _rows = next;
        return Result.Success();
    }
}
