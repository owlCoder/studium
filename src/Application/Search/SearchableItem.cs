using Application.Access;
using Domain.Search;

namespace Application.Search;

/// <summary>
/// Zajednički oblik sadržaja koji se pretražuje: izvođenje, obaveštenje,
/// materijal ili zadatak, sa stanjem Nacrt/Objavljeno/Povučeno (ST-018, US-5).
/// Ne baca izuzetke: nepotpuna stavka (bez id-a, izvođenja ili naziva) ima
/// <see cref="IsComplete"/> = false i izvori je ne vraćaju u rezultatima.
/// </summary>
public sealed record SearchableItem
{
    public Guid Id { get; }
    public ContentType Type { get; }
    public Guid OfferingId { get; }
    public string Title { get; }
    public string Description { get; }
    public ContentState State { get; }

    /// <summary>
    /// Da li stavka ima sve što pretraga traži: id, izvođenje i naziv.
    /// </summary>
    public bool IsComplete =>
        Id != Guid.Empty && OfferingId != Guid.Empty && Title.Length > 0;

    public SearchableItem(
        Guid id,
        ContentType type,
        Guid offeringId,
        string? title,
        string? description,
        ContentState state)
    {
        Id = id;
        Type = type;
        OfferingId = offeringId;
        Title = title?.Trim() ?? string.Empty;
        Description = description?.Trim() ?? string.Empty;
        State = state;
    }
}
