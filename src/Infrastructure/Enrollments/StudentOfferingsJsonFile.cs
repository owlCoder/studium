using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Courses;
using Domain.Enrollments;
using Domain.Offerings;

namespace Infrastructure.Enrollments;

/// <summary>
/// JSON fajl sa tabelama za US-7.1: predmeti, izvođenja i članstva studenata.
/// Migracija: ako fajla nema, pravi se fajl verzije <see cref="CurrentVersion"/> sa početnim podacima.
/// </summary>
public static class StudentOfferingsJsonFile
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

        [JsonPropertyName("courses")]
        public List<CourseRow> Courses { get; set; } = new();

        [JsonPropertyName("offerings")]
        public List<OfferingRow> Offerings { get; set; } = new();

        [JsonPropertyName("memberships")]
        public List<MembershipRow> Memberships { get; set; } = new();
    }

    public sealed class CourseRow
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    public sealed class OfferingRow
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("course_id")]
        public Guid CourseId { get; set; }

        [JsonPropertyName("academic_year")]
        public string AcademicYear { get; set; } = string.Empty;
    }

    public sealed class MembershipRow
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("student_id")]
        public Guid StudentId { get; set; }

        [JsonPropertyName("offering_id")]
        public Guid OfferingId { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;
    }

    // Migracija: fajla nema → pravi se sa početnim podacima. Postojeći fajl se ne dira.
    public static void EnsureCreated(string path, Content seed)
    {
        if (File.Exists(path))
        {
            return;
        }

        if (Path.GetDirectoryName(Path.GetFullPath(path)) is string folder && folder.Length > 0)
        {
            Directory.CreateDirectory(folder);
        }

        seed.Version = CurrentVersion;
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(seed, Options));
        File.Move(temporary, path, overwrite: true);
    }

    // Čita tabele. Nema fajla → prazne tabele.
    public static Content Read(string path)
    {
        if (!File.Exists(path))
        {
            return new Content();
        }

        var content = JsonSerializer.Deserialize<Content>(File.ReadAllText(path), Options) is Content read ? read : new Content();
        return content.Version == CurrentVersion ? content : new Content();
    }

    // Pravi sadržaj fajla od domenskih objekata (početni podaci i testovi).
    public static Content FromDomain(IEnumerable<Course> courses, IEnumerable<Offering> offerings, IEnumerable<Membership> memberships) => new()
    {
        Version = CurrentVersion,
        Courses = courses.Select(course => new CourseRow { Id = course.Id, Code = course.Code, Name = course.Name }).ToList(),
        Offerings = offerings.Select(offering => new OfferingRow { Id = offering.Id, CourseId = offering.CourseId, AcademicYear = offering.AcademicYear }).ToList(),
        Memberships = memberships.Select(membership => new MembershipRow { Id = membership.Id, StudentId = membership.StudentId, OfferingId = membership.OfferingId, Status = membership.Status.ToString() }).ToList()
    };
}
