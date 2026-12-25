using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Announcements;

namespace Infrastructure.Announcements;


public sealed class JsonPublishRightStore : IPublishRightReader
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly object _gate = new();
    private readonly string _path;
    private readonly bool _canWrite;
    private readonly HashSet<(Guid UserId, Guid OfferingId)> _rights;

    public JsonPublishRightStore(string path)
    {
        _path = path;
        var content = File.Exists(path) ? Read(path) : new Content { Version = CurrentVersion };
        _canWrite = content.Version == CurrentVersion;
        _rights = _canWrite
            ? content.Rights.Select(row => (row.UserId, row.OfferingId)).ToHashSet()
            : new HashSet<(Guid UserId, Guid OfferingId)>();
    }

    public void Grant(Guid userId, Guid offeringId)
    {
        lock (_gate)
        {
            if (_canWrite && _rights.Add((userId, offeringId)))
            {
                Save();
            }
        }
    }

    public void Revoke(Guid userId, Guid offeringId)
    {
        lock (_gate)
        {
            if (_canWrite && _rights.Remove((userId, offeringId)))
            {
                Save();
            }
        }
    }

    public Task<bool> HasPublishRightAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            return Task.FromResult(_rights.Contains((userId, offeringId)));
        }
    }

    // Upiše cijeli fajl: prvo .tmp, pa zamjena (kao AnnouncementJsonFile.Write).
    private void Save()
    {
        if (Path.GetDirectoryName(Path.GetFullPath(_path)) is string folder && folder.Length > 0)
        {
            Directory.CreateDirectory(folder);
        }

        var content = new Content
        {
            Version = CurrentVersion,
            Rights = _rights.Select(right => new Row { UserId = right.UserId, OfferingId = right.OfferingId }).ToList()
        };
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(content, Options));
        File.Move(temporary, _path, overwrite: true);
    }

    private static Content Read(string path) =>
        JsonSerializer.Deserialize<Content>(File.ReadAllText(path), Options) is Content content ? content : new Content();

    public sealed class Content
    {
        [JsonPropertyName("version")]
        public int Version { get; set; }

        [JsonPropertyName("rights")]
        public List<Row> Rights { get; set; } = new();
    }

    public sealed class Row
    {
        [JsonPropertyName("user_id")]
        public Guid UserId { get; set; }

        [JsonPropertyName("offering_id")]
        public Guid OfferingId { get; set; }
    }
}
