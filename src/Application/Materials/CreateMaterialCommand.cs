using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za kreiranje nastavnog materijala kao nacrta (ST-009).
/// <see cref="RequestingUserId"/> je identitet prijavljenog korisnika
/// koji kreira materijal; mora pripadati nastavnom osoblju izvođenja (ST-005).
/// </summary>
public sealed class CreateMaterialCommand
{
    public CreateMaterialCommand(
        Guid requestingUserId,
        Guid courseOfferingId,
        string name,
        string description,
        Guid folderId = default)
    {
        RequestingUserId = requestingUserId;
        CourseOfferingId = courseOfferingId;
        Name = name;
        Description = description;
        FolderId = folderId;
    }

    public Guid RequestingUserId { get; }
    public Guid CourseOfferingId { get; }
    public string Name { get; }
    public string Description { get; }

    /// <summary>
    /// Fascikla u koju materijal ide (ST-010, US-05);
    /// <see cref="MaterialFolder.RootId"/> (podrazumevano) znači koren izvođenja.
    /// </summary>
    public Guid FolderId { get; }
}
