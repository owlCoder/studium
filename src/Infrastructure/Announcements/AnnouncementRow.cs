using System.Text.Json.Serialization;

namespace Infrastructure.Announcements;

/// <summary>
/// Jedan red tabele obaveštenja u JSON fajlu (US-8.1)
/// (announcements: offering_id, author_id, created_at, published_at, updated_at).
/// </summary>
public sealed class AnnouncementRow
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }

    [JsonPropertyName("offering_id")]
    public Guid OfferingId { get; set; }

    [JsonPropertyName("author_id")]
    public Guid AuthorId { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("body")]
    public string Body { get; set; } = string.Empty;

    [JsonPropertyName("state")]
    public string State { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    //Dok obaveštenje nije objavljeno: "0001-01-01T00:00:00+00:00" (podrazumevana vrednost)
    [JsonPropertyName("published_at")]
    public DateTimeOffset PublishedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }
}
