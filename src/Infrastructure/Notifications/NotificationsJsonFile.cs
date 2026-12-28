using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Common;
using Domain.Notifications;

namespace Infrastructure.Notifications;

/// <summary>
/// ST-017, US-01: JSON fajl sa obaveštenjima (skladište D1).
/// Oštećen fajl se prijavljuje kao neispravan i nikad se ne prepisuje praznim.
/// Greške fajla i JSON-a ovde, na granici sa frameworkom, postaju ishod sa porukom; ništa se ne baca.
/// </summary>
public static class NotificationsJsonFile
{
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Sadržaj fajla: verzija formata i lista zapisa.</summary>
    public sealed class Content
    {
        [JsonPropertyName("version")]
        public int Version { get; set; }

        [JsonPropertyName("notifications")]
        public List<NotificationRow>? Notifications { get; set; } = new();
    }

    /// <summary>Jedno obaveštenje onako kako stoji u fajlu.</summary>
    public sealed class NotificationRow
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("recipient_id")]
        public Guid RecipientId { get; set; }

        [JsonPropertyName("event_type")]
        public string? EventType { get; set; }

        [JsonPropertyName("source_type")]
        public string? SourceKind { get; set; }

        [JsonPropertyName("source_id")]
        public Guid SourceId { get; set; }

        [JsonPropertyName("summary")]
        public string? Summary { get; set; }

        [JsonPropertyName("event_key")]
        public string? EventKey { get; set; }

        [JsonPropertyName("created_at")]
        public DateTimeOffset CreatedAt { get; set; }

        [JsonPropertyName("is_read")]
        public bool IsRead { get; set; }
    }

    /// <summary>Ishod čitanja: obaveštenja iz fajla i da li je fajl ispravan.</summary>
    public sealed class Loaded
    {
        public Loaded(IReadOnlyList<Notification> notifications, bool isValid, string error)
        {
            Notifications = notifications;
            IsValid = isValid;
            Error = error;
        }

        public IReadOnlyList<Notification> Notifications { get; }
        public bool IsValid { get; }
        public string Error { get; }
    }

    /// <summary>
    /// Nema fajla: prazno i ispravno (prvo pokretanje).
    /// Oštećen fajl, nepoznata verzija, neispravan zapis ili duplikat: neispravno, fajl se ne dira.
    /// </summary>
    public static Loaded Load(string path)
    {
        if (!File.Exists(path))
            return new Loaded(Array.Empty<Notification>(), true, string.Empty);

        Content? content;
        try
        {
            content = JsonSerializer.Deserialize<Content>(File.ReadAllText(path), Options);
        }
        catch (JsonException)
        {
            return Invalid("Fajl sa obaveštenjima nije ispravan JSON.");
        }
        catch (IOException)
        {
            return Invalid("Fajl sa obaveštenjima ne može da se pročita.");
        }
        catch (UnauthorizedAccessException)
        {
            return Invalid("Nema dozvole za čitanje fajla sa obaveštenjima.");
        }

        if (content is null || content.Notifications is null)
            return Invalid("Fajl sa obaveštenjima je prazan ili nepotpun.");
        if (content.Version != CurrentVersion)
            return Invalid("Nepoznata verzija fajla sa obaveštenjima.");

        var notifications = new List<Notification>();
        var ids = new HashSet<Guid>();
        var events = new HashSet<(Guid, string)>();
        foreach (var row in content.Notifications)
        {
            if (row is null)
                return Invalid("Fajl sa obaveštenjima sadrži prazan zapis.");

            var restored = ToNotification(row);
            if (!restored.IsSuccess || restored.Value is not Notification notification)
                return Invalid("Fajl sadrži neispravno obaveštenje: " + restored.Error);

            if (!ids.Add(notification.Id) || !events.Add((notification.RecipientId, notification.EventKey)))
                return Invalid("Fajl sa obaveštenjima sadrži duplikat.");

            notifications.Add(notification);
        }

        return new Loaded(notifications, true, string.Empty);
    }

    /// <summary>
    /// Upisuje sva obaveštenja: prvo u privremeni fajl, pa njime menja stari,
    /// da prekid usred upisa ne ostavi poluzapisan fajl.
    /// </summary>
    public static Result TryWrite(string path, IEnumerable<Notification> notifications)
    {
        var content = new Content
        {
            Version = CurrentVersion,
            Notifications = notifications.Select(ToRow).ToList()
        };
        var json = JsonSerializer.Serialize(content, Options);

        try
        {
            var fullPath = Path.GetFullPath(path);
            var folder = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            var temporary = fullPath + ".tmp";
            File.WriteAllText(temporary, json);
            File.Move(temporary, fullPath, overwrite: true);
            return Result.Success();
        }
        catch (IOException)
        {
            return Result.Failure("Fajl sa obaveštenjima ne može da se upiše.");
        }
        catch (UnauthorizedAccessException)
        {
            return Result.Failure("Nema dozvole za upis fajla sa obaveštenjima.");
        }
        catch (ArgumentException)
        {
            return Result.Failure("Putanja do fajla sa obaveštenjima nije ispravna.");
        }
        catch (NotSupportedException)
        {
            return Result.Failure("Putanja do fajla sa obaveštenjima nije podržana.");
        }
    }

    /// <summary>
    /// Seed (zahtev 4.1): ako fajla nema, upisuje početna obaveštenja.
    /// Postojeći fajl, ispravan ili oštećen, ne dira se.
    /// </summary>
    public static Result EnsureCreated(string path, IEnumerable<Notification> seed)
    {
        if (File.Exists(path))
            return Result.Success();

        return TryWrite(path, seed);
    }

    /// <summary>Domensko obaveštenje u zapis za fajl.</summary>
    public static NotificationRow ToRow(Notification notification) => new()
    {
        Id = notification.Id,
        RecipientId = notification.RecipientId,
        EventType = notification.EventType.ToString(),
        SourceKind = notification.Source.Type.ToString(),
        SourceId = notification.Source.Id,
        Summary = notification.Summary,
        EventKey = notification.EventKey,
        CreatedAt = notification.CreatedAt,
        IsRead = notification.IsRead
    };

    /// <summary>
    /// Zapis iz fajla u domensko obaveštenje, kroz iste domenske provere (Notification.Create).
    /// </summary>
    public static Result<Notification> ToNotification(NotificationRow row)
    {
        if (!Enum.TryParse<NotificationEventType>(row.EventType, out var eventType))
            return Result<Notification>.Failure("Nepoznata vrsta događaja.");
        if (!Enum.TryParse<SourceType>(row.SourceKind, out var sourceType))
            return Result<Notification>.Failure("Nepoznata vrsta izvora.");

        var created = Notification.Create(
            row.Id,
            row.RecipientId,
            eventType,
            new SourceReference(sourceType, row.SourceId),
            row.Summary,
            row.EventKey,
            row.CreatedAt);

        if (row.IsRead && created.Value is Notification restored)
            restored.MarkAsRead();

        return created;
    }

    /// <summary>Nezavisna kopija obaveštenja, da izmena spolja ne promeni skladište.</summary>
    public static Notification Copy(Notification notification) =>
        ToNotification(ToRow(notification)).Value is Notification copy ? copy : notification;

    private static Loaded Invalid(string error) =>
        new(Array.Empty<Notification>(), false, error);
}
