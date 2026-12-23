namespace Application.Materials;

/// <summary>
/// Zahtev za kreiranje nastavnog materijala kao nacrta (ST-009).
/// <paramref name="RequestingUserId"/> je identitet prijavljenog korisnika
/// koji kreira materijal; mora pripadati nastavnom osoblju izvođenja (ST-005).
/// <paramref name="FolderId"/> je fascikla u koju materijal ide (ST-010, US-05);
/// <c>null</c> znači koren izvođenja.
/// </summary>
public sealed record CreateMaterialCommand(
    Guid RequestingUserId,
    Guid CourseOfferingId,
    string Name,
    string? Description,
    Guid? FolderId = null);
