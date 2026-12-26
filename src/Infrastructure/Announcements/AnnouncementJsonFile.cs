using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Announcements;

namespace Infrastructure.Announcements;

/// <summary>
/// Čitanje i upis JSON fajla sa tabelom obaveštenja (US-8.1).
/// Migracija: ako fajla nema, pravi se fajl verzije <see cref="CurrentVersion"/> sa početnim testnim podacima.
/// </summary>
public static class AnnouncementJsonFile
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public sealed class Content
    {
        [JsonPropertyName("version")]
        public int Version { get; set; }

        [JsonPropertyName("announcements")]
        public List<AnnouncementRow> Announcements { get; set; } = new();
    }

    public sealed class Loaded
    {
        public Loaded(IReadOnlyList<Announcement> rows, bool canWrite)
        {
            Rows = rows;
            CanWrite = canWrite;
        }

        public IReadOnlyList<Announcement> Rows { get; }
        public bool CanWrite { get; }
    }

    // Učitava tabelu. Fajla nema → migracija (novi fajl sa početnim podacima)
    public static Loaded Load(string path, IReadOnlyList<Announcement> seed)
    {
        if (!File.Exists(path))
        {
            Write(path, seed);
            return new Loaded(seed, true);
        }

        var content = Read(path);
        if (content.Version != CurrentVersion)
        {
            return new Loaded(Array.Empty<Announcement>(), false);
        }

        var all = content.Announcements.Select(ToDomain).ToList();
        var valid = all.Where(row => row.Validate().IsSuccess).DistinctBy(row => row.Id).ToList();
        return new Loaded(valid, valid.Count == all.Count);
    }

    public static void Write(string path, IReadOnlyList<Announcement> rows)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(path)) is string folder && folder.Length > 0)
        {
            Directory.CreateDirectory(folder);
        }

        var content = new Content { Version = CurrentVersion, Announcements = rows.Select(ToRow).ToList() };
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(content, Options));
        File.Move(temporary, path, overwrite: true);
    }

    private static Content Read(string path) =>
        JsonSerializer.Deserialize<Content>(File.ReadAllText(path), Options) is Content content ? content : new Content();

    private static Announcement ToDomain(AnnouncementRow row)
    {
        var state = Enum.TryParse<AnnouncementState>(row.State, out var parsed) ? parsed : default;
        return Announcement.Restore(row.Id, row.OfferingId, row.AuthorId, row.Title, row.Body, state, row.CreatedAt, row.PublishedAt, row.UpdatedAt);
    }

    private static AnnouncementRow ToRow(Announcement announcement) => new()
    {
        Id = announcement.Id,
        OfferingId = announcement.OfferingId,
        AuthorId = announcement.AuthorId,
        Title = announcement.Title,
        Body = announcement.Body,
        State = announcement.State.ToString(),
        CreatedAt = announcement.CreatedAt,
        PublishedAt = announcement.PublishedAt,
        UpdatedAt = announcement.UpdatedAt
    };
}
