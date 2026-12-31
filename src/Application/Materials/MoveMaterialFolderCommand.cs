using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za premeštanje fascikle, sa svim sadržajem, u drugu fasciklu ili u koren izvođenja (ST-010, US-08).
/// Izvođenje se ne šalje, nego se čita iz same fascikle, pa se pravo
/// ne može proveriti nad pogrešnim izvođenjem (ST-005).
/// <see cref="TargetFolderId"/> je nova nadređena fascikla;
/// <see cref="MaterialFolder.RootId"/> znači koren izvođenja.
/// </summary>
public sealed class MoveMaterialFolderCommand
{
    public MoveMaterialFolderCommand(Guid requestingUserId, Guid folderId, Guid targetFolderId)
    {
        RequestingUserId = requestingUserId;
        FolderId = folderId;
        TargetFolderId = targetFolderId;
    }

    public Guid RequestingUserId { get; }
    public Guid FolderId { get; }
    public Guid TargetFolderId { get; }
}
