using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Infrastructure.Identity;

public static class IdentityJsonFile
{
    public const int CurrentVersion = 1;

    private static readonly object Gate = new();

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public sealed class Content
    {
        [JsonPropertyName("version")]
        public int Version { get; set; }

        [JsonPropertyName("sessions")]
        public List<SessionRow> Sessions { get; set; } = new();

        [JsonPropertyName("accounts")]
        public List<AccountRow> Accounts { get; set; } = new();
    }

    public sealed class SessionRow
    {
        [JsonPropertyName("token_hash")]
        public string TokenHash { get; set; } = string.Empty;

        [JsonPropertyName("user_id")]
        public Guid UserId { get; set; }
    }

    public sealed class AccountRow
    {
        [JsonPropertyName("user_id")]
        public Guid UserId { get; set; }

        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }
    }

    public static Content Read(string path)
    {
        lock (Gate)
        {
            return Load(path);
        }
    }

    public static void Change(string path, Action<Content> change)
    {
        lock (Gate)
        {
            var content = Load(path);
            change(content);
            Save(path, content);
        }
    }

    private static Content Load(string path)
    {
        if (!File.Exists(path))
        {
            return new Content();
        }

        var content = JsonSerializer.Deserialize<Content>(File.ReadAllText(path), Options) is Content read ? read : new Content();
        return content.Version == CurrentVersion ? content : new Content();
    }

    private static void Save(string path, Content content)
    {
        if (Path.GetDirectoryName(Path.GetFullPath(path)) is string folder && folder.Length > 0)
        {
            Directory.CreateDirectory(folder);
        }

        content.Version = CurrentVersion;
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(content, Options));
        File.Move(temporary, path, overwrite: true);
    }
}
