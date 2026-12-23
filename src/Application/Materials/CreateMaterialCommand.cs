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
        string? description)
    {
        RequestingUserId = requestingUserId;
        CourseOfferingId = courseOfferingId;
        Name = name;
        Description = description;
    }

    public Guid RequestingUserId { get; }
    public Guid CourseOfferingId { get; }
    public string Name { get; }
    public string? Description { get; }
}
