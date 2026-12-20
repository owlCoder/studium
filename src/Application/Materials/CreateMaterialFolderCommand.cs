namespace Application.Materials;

/// <summary>
/// Zahtev za kreiranje fascikle u korenu izvođenja predmeta (ST-010, US-01).
/// <paramref name="RequestingUserId"/> je identitet prijavljenog korisnika;
/// mora pripadati nastavnom osoblju izvođenja (ST-005).
/// </summary>
public sealed record CreateMaterialFolderCommand(
    Guid RequestingUserId,
    Guid CourseOfferingId,
    string Name);
