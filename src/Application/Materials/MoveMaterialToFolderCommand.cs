using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Zahtev za premeštanje materijala u drugu fasciklu ili u koren izvođenja (ST-010, US-06).
/// <see cref="RequestingUserId"/> je identitet prijavljenog korisnika; mora pripadati
/// nastavnom osoblju izvođenja materijala (ST-005). Izvođenje se ne šalje u zahtevu, nego se
/// čita iz samog materijala, pa se pravo ne može proveriti nad pogrešnim izvođenjem.
/// <see cref="TargetFolderId"/> je odredišna fascikla;
/// <see cref="MaterialFolder.RootId"/> znači koren izvođenja.
/// </summary>
public sealed class MoveMaterialToFolderCommand
{
    public MoveMaterialToFolderCommand(Guid requestingUserId, Guid materialId, Guid targetFolderId)
    {
        RequestingUserId = requestingUserId;
        MaterialId = materialId;
        TargetFolderId = targetFolderId;
    }

    public Guid RequestingUserId { get; }
    public Guid MaterialId { get; }
    public Guid TargetFolderId { get; }
}
