using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Activities;

namespace Infrastructure.Activities;

/// <summary>
/// US-7.3, US-7.9: JSON fajl sa tabelama aktivnosti, predaja i pojedinačnih rokova (trajno skladište).
/// Migracija: ako fajla nema, pravi se fajl verzije <see cref="CurrentVersion"/> sa početnim podacima.
/// </summary>
public static class ActivitiesJsonFile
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

        [JsonPropertyName("activities")]
        public List<ActivityRow> Activities { get; set; } = new();

        [JsonPropertyName("submissions")]
        public List<SubmissionRow> Submissions { get; set; } = new();

        [JsonPropertyName("individual_deadlines")]
        public List<IndividualDeadlineRow> IndividualDeadlines { get; set; } = new();
    }

    public sealed class ActivityRow
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("offering_id")]
        public Guid OfferingId { get; set; }

        [JsonPropertyName("activity_type")]
        public string ActivityType { get; set; } = string.Empty;

        [JsonPropertyName("is_published")]
        public bool IsPublished { get; set; }

        [JsonPropertyName("deadline")]
        public DateTimeOffset Deadline { get; set; }
    }

    public sealed class SubmissionRow
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("activity_id")]
        public Guid ActivityId { get; set; }

        [JsonPropertyName("student_id")]
        public Guid StudentId { get; set; }

        [JsonPropertyName("state")]
        public string State { get; set; } = string.Empty;
    }

    public sealed class IndividualDeadlineRow
    {
        [JsonPropertyName("activity_id")]
        public Guid ActivityId { get; set; }

        [JsonPropertyName("student_id")]
        public Guid StudentId { get; set; }

        [JsonPropertyName("deadline")]
        public DateTimeOffset Deadline { get; set; }
    }

    // Migracija: fajla nema → pravi se sa početnim podacima. Postojeći fajl se ne dira.
    public static void EnsureCreated(string path, Content seed)
    {
        if (File.Exists(path))
        {
            return;
        }

        Write(path, seed);
    }

    public sealed class Loaded
    {
        public Loaded(Content content, bool canWrite)
        {
            Content = content;
            CanWrite = canWrite;
        }

        public Content Content { get; }
        public bool CanWrite { get; }
    }

    // Čita tabele. Nema fajla → prazne tabele, upis dozvoljen.
    // Druga verzija ili tabela koja nedostaje → podaci se ne čitaju i upis se odbija,
    // da se fajl koji ne razumemo ne bi prepisao i tiho izgubio.
    public static Loaded Load(string path)
    {
        if (!File.Exists(path))
        {
            return new Loaded(new Content(), true);
        }

        // Granica prema fajlu (kao ADR-0005): oštećen ili prazan JSON se ne propušta kao izuzetak,
        // nego se fajl ne čita i upis se odbija, pa podaci ostaju netaknuti.
        Content content;
        try
        {
            content = JsonSerializer.Deserialize<Content>(File.ReadAllText(path), Options) is Content read ? read : new Content();
        }
        catch (JsonException)
        {
            return new Loaded(new Content(), false);
        }
        var hasAllTables = content.Activities is List<ActivityRow>
            && content.Submissions is List<SubmissionRow>
            && content.IndividualDeadlines is List<IndividualDeadlineRow>;

        if (content.Version != CurrentVersion || !hasAllTables)
        {
            return new Loaded(new Content(), false);
        }

        // Prazan red ([null]) nema podataka: izbacuje se, da ga ostatak koda ne bi čitao.
        content.Activities.RemoveAll(row => row is not ActivityRow);
        content.Submissions.RemoveAll(row => row is not SubmissionRow);
        content.IndividualDeadlines.RemoveAll(row => row is not IndividualDeadlineRow);
        return new Loaded(content, true);
    }

    // Upis ide u privremeni fajl, pa se zamenjuje ciljni, da prekid ne ostavi poluzapisan fajl.
    public static void Write(string path, Content content)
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

    public static ActivityRow ToRow(Activity activity) => new()
    {
        Id = activity.Id,
        OfferingId = activity.OfferingId,
        ActivityType = activity.ActivityType,
        IsPublished = activity.IsPublished,
        Deadline = activity.Deadline
    };

    public static SubmissionRow ToRow(ActivitySubmission submission) => new()
    {
        Id = submission.Id,
        ActivityId = submission.ActivityId,
        StudentId = submission.StudentId,
        State = submission.State.ToString()
    };

    public static IndividualDeadlineRow ToRow(IndividualDeadline deadline) => new()
    {
        ActivityId = deadline.ActivityId,
        StudentId = deadline.StudentId,
        Deadline = deadline.Deadline
    };

    // Red bez vrste (u fajlu "activity_type": null) postaje aktivnost bez vrste; Validate je odbije, pa se red preskače.
    public static Activity ToActivity(ActivityRow row) =>
        new(row.Id, row.OfferingId, row.ActivityType is string type ? type : string.Empty, row.IsPublished, row.Deadline);

    // Nepoznato stanje se čita kao povučena predaja: takva predaja ne zatvara aktivnost.
    public static ActivitySubmission ToSubmission(SubmissionRow row) =>
        new(row.Id, row.ActivityId, row.StudentId,
            Enum.TryParse<ActivitySubmissionState>(row.State, out var state) ? state : ActivitySubmissionState.Withdrawn);

    public static IndividualDeadline ToIndividualDeadline(IndividualDeadlineRow row) =>
        new(row.ActivityId, row.StudentId, row.Deadline);
}
