using Application.Users;
using Domain.Common;
using Domain.Users;
using Infrastructure.Persistence;

namespace Infrastructure.Users;

/// <summary>
/// ST-002: trajno skladište korisnika u JSON fajlu (ADR-0009).
/// Pravila (jedinstven ID i lower(username), poslednji administrator) i dalje proverava
/// <see cref="InMemoryUserRepository"/> tima ST-001; ova klasa posle svake uspešne izmene upisuje fajl.
/// Izmena i upis su pod istim zaključavanjem. Ako upis ne uspe, vraća se poslednje sačuvano stanje.
/// </summary>
public sealed class JsonUserRepository : IUserRepository
{
    public const string StorageInvalid = "UserStorageInvalid";
    public const string StorageUnavailable = "UserStorageUnavailable";

    // Uloga i stanje su opcioni samo da bi izostavljena vrednost bila greška,
    // a ne prva vrednost enuma (Administrator, odnosno Active).
    private sealed record Row(Guid Id, string FirstName, string LastName, string Username, UserRole? Role,
        string? Email, bool IsEmailConfirmed, UserStatus? Status, bool IsActivated,
        DateTimeOffset? ActivatedAtUtc, string? PasswordHash);

    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile InMemoryUserRepository _users;
    private List<Row> _saved;

    private JsonUserRepository(string path, List<Row> rows, IEnumerable<User> users)
    {
        _path = path;
        _saved = rows;
        _users = new InMemoryUserRepository(users);
    }

    /// <summary>
    /// Otvara skladište. Početni korisnici se upisuju samo ako fajl još ne postoji.
    /// Neispravan fajl daje neuspeh i ostaje netaknut, da se podaci ne bi tiho izgubili.
    /// </summary>
    public static Result<JsonUserRepository> Open(string path, IEnumerable<User> initialUsers)
    {
        try
        {
            if (!File.Exists(path))
            {
                JsonFile.Write(path, initialUsers.Select(ToRow).ToList());
            }

            var rows = JsonFile.Read(path, new List<Row>());
            var users = ToUsers(rows);
            return users.IsSuccess
                ? Result<JsonUserRepository>.Success(new JsonUserRepository(path, rows, users.Value!))
                : Result<JsonUserRepository>.Failure(users.Error);
        }
        catch (InvalidDataException)
        {
            return Result<JsonUserRepository>.Failure(StorageInvalid);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Result<JsonUserRepository>.Failure(StorageUnavailable);
        }
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _users.GetByIdAsync(id, cancellationToken);

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        _users.GetByUsernameAsync(username, cancellationToken);

    public Task<Result> AddAsync(User user, CancellationToken cancellationToken = default) =>
        ChangeAsync(users => users.AddAsync(user, cancellationToken), () => user.Id);

    public Task<Result> UpdateAsync(User user, CancellationToken cancellationToken = default) =>
        ChangeAsync(users => users.UpdateAsync(user, cancellationToken), () => user.Id);

    public Task<Result> TryDeactivateAsync(Guid actorId, Guid targetUserId,
        CancellationToken cancellationToken = default) =>
        ChangeAsync(users => users.TryDeactivateAsync(actorId, targetUserId, cancellationToken), () => targetUserId);

    private async Task<Result> ChangeAsync(
        Func<InMemoryUserRepository, Task<Result>> change, Func<Guid> changedId)
    {
        await _gate.WaitAsync();
        try
        {
            var changed = await change(_users);
            return changed.IsSuccess ? await SaveAsync(changedId()) : changed;
        }
        finally
        {
            _gate.Release();
        }
    }

    // Upisuje se samo izmenjeni nalog; ostali redovi ostaju kakvi su poslednji put sačuvani.
    private async Task<Result> SaveAsync(Guid id)
    {
        if (await _users.GetByIdAsync(id) is not User user)
        {
            return Result.Failure(UserErrorCodes.UserNotFound);
        }

        var rows = _saved.Where(row => row.Id != id).Append(ToRow(user)).ToList();
        try
        {
            JsonFile.Write(_path, rows);
            _saved = rows;
            return Result.Success();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Nesačuvana izmena ne sme da ostane vidljiva.
            _users = new InMemoryUserRepository(ToUsers(_saved).Value);
            return Result.Failure(StorageUnavailable);
        }
    }

    private static Result<List<User>> ToUsers(List<Row> rows)
    {
        var users = new List<User>();
        foreach (var row in rows)
        {
            if (row is not { Role: UserRole role, Status: UserStatus status })
            {
                return Result<List<User>>.Failure(StorageInvalid);
            }

            var restored = User.Restore(row.Id, row.FirstName, row.LastName, row.Username, role, row.Email,
                row.IsEmailConfirmed, status, row.IsActivated, row.ActivatedAtUtc, row.PasswordHash);
            if (restored.Value is not User user)
            {
                return Result<List<User>>.Failure(StorageInvalid);
            }

            users.Add(user);
        }

        // Username je već malim slovima, pa se ovde proverava lower(username).
        var unique = users.DistinctBy(user => user.Id).Count() == users.Count &&
                     users.DistinctBy(user => user.Username).Count() == users.Count;
        return unique ? Result<List<User>>.Success(users) : Result<List<User>>.Failure(StorageInvalid);
    }

    private static Row ToRow(User user) => new(user.Id, user.FirstName, user.LastName, user.Username, user.Role,
        user.Email, user.IsEmailConfirmed, user.Status, user.IsActivated, user.ActivatedAtUtc, user.PasswordHash);
}
