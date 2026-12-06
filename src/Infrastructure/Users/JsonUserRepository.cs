using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Access;
using Application.Auth;
using Application.Users;
using Domain.Users;

namespace Infrastructure.Users;

/// <summary>
/// Skladište korisnika (ST-002, ADR-0007): fajl korisnici.json sa jedinstvenim lower(username).
/// Bez putanje radi samo u memoriji (testovi). Isto skladište koriste prijava, promena lozinke
/// i provera ovlašćenja, pa podaci ne mogu da se razilaze.
/// </summary>
public sealed class JsonUserRepository :
    IUserRepository, IUserLookup, IPasswordAccountRepository, IAccountReader, IAccountActivationRepository
{
    // Uloga je opciona samo da bi izostavljena uloga u fajlu bila greška, a ne Administrator.
    private sealed record Row(Guid Id, string Username, UserRole? Role, string? PasswordHash,
        bool IsActive, string? ActivationTokenHash, DateTimeOffset? ActivationTokenExpiresAt);

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string? _path;
    private readonly Func<IEnumerable<User>> _seed;
    private readonly object _gate = new();
    private List<Row>? _rows; // null dok fajl nije učitan

    public JsonUserRepository(string? path, Func<IEnumerable<User>>? seed = null)
    {
        _path = path;
        _seed = seed ?? (() => Array.Empty<User>());
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Find(r => r.Id == id));
    }

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(string.IsNullOrWhiteSpace(username)
            ? null
            : Find(r => Key(r.Username) == Key(username)));
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            List<Row> rows = Load();
            if (rows.Any(r => r.Id == user.Id || Key(r.Username) == Key(user.Username)))
            {
                throw new InvalidOperationException("Korisnik ili korisničko ime već postoji.");
            }

            Save(rows.Append(ToRow(user)).ToList());
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            List<Row> rows = Load();
            if (!rows.Any(r => r.Id == user.Id))
            {
                throw new InvalidOperationException("Korisnik ne postoji.");
            }

            if (rows.Any(r => r.Id != user.Id && Key(r.Username) == Key(user.Username)))
            {
                throw new InvalidOperationException("Korisničko ime je već zauzeto.");
            }

            Save(rows.Select(r => r.Id == user.Id ? ToRow(user) : r).ToList());
        }

        return Task.CompletedTask;
    }

    // Prijava (IUserLookup)
    public Task<User?> FindByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default)
    {
        return GetByUsernameAsync(normalizedUsername, cancellationToken);
    }

    // Promena lozinke (IPasswordAccountRepository)
    public async Task<PasswordAccount?> GetAccountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        User? user = await GetByIdAsync(userId, cancellationToken);
        return user?.PasswordHash is null ? null : new PasswordAccount(user.PasswordHash, user.IsActive);
    }

    public async Task UpdatePasswordHashAsync(Guid userId, string newPasswordHash,
        CancellationToken cancellationToken = default)
    {
        User user = await GetByIdAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Nalog ne postoji.");
        await UpdateAsync(new User(user.Id, user.Username, user.Role, newPasswordHash, user.IsActive),
            cancellationToken);
    }

    
    // Aktivacija naloga (IAccountActivationRepository)
    public Task SaveAsync(User user, CancellationToken cancellationToken = default)
    {
        return UpdateAsync(user, cancellationToken);
    }

    // Provera ovlašćenja pri svakom zahtevu (IAccountReader)
    public async Task<AccountInfo?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        User? user = await GetByIdAsync(id, cancellationToken);
        return user is null ? null : new AccountInfo(user.Id, user.Role, user.IsActive, user.IsActivated);
    }

    private static string Key(string username) => User.NormalizeUsername(username);

    // Vraća nov objekat: izmena bez UpdateAsync ne menja sačuvane podatke.
    private User? Find(Func<Row, bool> match)
    {
        lock (_gate)
        {
            Row? row = Load().FirstOrDefault(match);
            return row is null ? null : ToUser(row);
        }
    }

    // Fajl se čita jednom. Neispravan fajl se prijavljuje i ne prepisuje (4.1), a demo
    // korisnici se upisuju samo kada fajl još ne postoji.
    private List<Row> Load()
    {
        if (_rows is not null)
        {
            return _rows;
        }

        if (_path is null || !File.Exists(_path))
        {
            Save(_seed().Select(ToRow).ToList());
            return _rows!;
        }

        try
        {
            List<Row> rows = JsonSerializer.Deserialize<List<Row>>(File.ReadAllText(_path), Json)
                ?? throw new JsonException("Fajl je prazan.");
            rows.ForEach(r => ToUser(r)); // svaki red mora da prođe pravila domena
            if (rows.DistinctBy(r => r.Id).Count() != rows.Count ||
                rows.DistinctBy(r => Key(r.Username)).Count() != rows.Count)
            {
                throw new JsonException("Isti korisnik ili korisničko ime se ponavlja.");
            }

            _rows = rows;
            return rows;
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException)
        {
            throw new InvalidDataException($"Fajl sa korisnicima '{_path}' nije ispravan.", ex);
        }
    }

    // Upis preko privremenog fajla; novo stanje važi tek kada upis uspe.
    private void Save(List<Row> rows)
    {
        if (_path is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            string temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(rows, Json));
            File.Move(temp, _path, overwrite: true);
        }

        _rows = rows;
    }

    private static Row ToRow(User u) => new(u.Id, u.Username, u.Role, u.PasswordHash, u.IsActive,
        u.ActivationTokenHash, u.ActivationTokenExpiresAt);

    private static User ToUser(Row r) => new(r.Id, r.Username,
        r.Role ?? throw new ArgumentException("Uloga nedostaje."),
        r.PasswordHash, r.IsActive, r.ActivationTokenHash, r.ActivationTokenExpiresAt);
}
