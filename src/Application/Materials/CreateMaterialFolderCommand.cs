using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za kreiranje fascikle na izvođenju predmeta (ST-010, US-01 i US-02).
/// </summary>
public sealed class CreateMaterialFolderCommand
{
    public CreateMaterialFolderCommand(
        Guid requestingUserId,
        Guid courseOfferingId,
        string name,
        Guid parentFolderId = default)
    {
        RequestingUserId = requestingUserId;
        CourseOfferingId = courseOfferingId;
        Name = name;
        ParentFolderId = parentFolderId;
    }

    /// <summary>
    /// Identitet prijavljenog korisnika; mora pripadati nastavnom osoblju izvođenja (ST-005).
    /// </summary>
    public Guid RequestingUserId { get; }

    public Guid CourseOfferingId { get; }
    public string Name { get; }

    /// <summary>
    /// Nadređena fascikla; <see cref="MaterialFolder.RootId"/> (podrazumevano) znači koren izvođenja.
    /// </summary>
    public Guid ParentFolderId { get; }
}
