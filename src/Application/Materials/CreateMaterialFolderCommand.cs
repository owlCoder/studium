namespace Application.Materials;

/// <summary>
/// Zahtev za kreiranje fascikle na izvođenju predmeta (ST-010, US-01 i US-02).
/// <paramref name="RequestingUserId"/> je identitet prijavljenog korisnika;
/// mora pripadati nastavnom osoblju izvođenja (ST-005).
/// <paramref name="ParentFolderId"/> je nadređena fascikla; <c>null</c> znači koren izvođenja.
/// </summary>
public sealed record CreateMaterialFolderCommand(
    Guid RequestingUserId,
    Guid CourseOfferingId,
    string Name,
    Guid? ParentFolderId = null);
