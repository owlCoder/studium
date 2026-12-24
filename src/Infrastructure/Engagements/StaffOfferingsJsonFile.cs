using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Courses;
using Domain.Offerings;
using Domain.Staff;

namespace Infrastructure.Engagements;


public static class StaffOfferingsJsonFile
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

        [JsonPropertyName("assignments")]
        public List<AssignmentRow> Assignments { get; set; } = new();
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

    public sealed class AssignmentRow
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("offering_id")]
        public Guid OfferingId { get; set; }

        [JsonPropertyName("user_id")]
        public Guid UserId { get; set; }

        [JsonPropertyName("responsibility")]
        public string Responsibility { get; set; } = string.Empty;

        [JsonPropertyName("removed_by")]
        public Guid RemovedBy { get; set; }

        [JsonPropertyName("removed_at")]
        public DateTimeOffset RemovedAt { get; set; }
    }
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




    public static Content Read(string path)
    {
        if (!File.Exists(path))
        {
            return new Content();
        }

        Content content;
        try
        {
            content = JsonSerializer.Deserialize<Content>(File.ReadAllText(path), Options) is Content read ? read : new Content();
        }
        catch (JsonException)
        {
            
            return new Content();
        }

        var hasAllTables = content.Courses is List<CourseRow>
            && content.Offerings is List<OfferingRow>
            && content.Assignments is List<AssignmentRow>;
        if (content.Version != CurrentVersion || !hasAllTables)
        {
            return new Content();
        }

        
        content.Courses.RemoveAll(row => row is not CourseRow);
        content.Offerings.RemoveAll(row => row is not OfferingRow);
        content.Assignments.RemoveAll(row => row is not AssignmentRow);
        return content;
    }


    public static Content FromDomain(IEnumerable<Course> courses, IEnumerable<Offering> offerings, IEnumerable<TeachingAssignment> assignments) => new()
    {
        Version = CurrentVersion,
        Courses = courses.Select(course => new CourseRow { Id = course.Id, Code = course.Code, Name = course.Name }).ToList(),
        Offerings = offerings.Select(offering => new OfferingRow { Id = offering.Id, CourseId = offering.CourseId, AcademicYear = offering.AcademicYear }).ToList(),
        Assignments = assignments.Select(assignment => new AssignmentRow
        {
            Id = assignment.Id,
            OfferingId = assignment.OfferingId,
            UserId = assignment.UserId,
            Responsibility = assignment.Responsibility.ToString(),
            RemovedBy = assignment.RemovedBy,
            RemovedAt = assignment.RemovedAt
        }).ToList()
    };
}
