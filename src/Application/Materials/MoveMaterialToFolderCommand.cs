namespace Application.Materials;

/// <summary>
/// Zahtev za premeštanje materijala u drugu fasciklu ili u koren izvođenja (ST-010, US-06).
/// <paramref name="RequestingUserId"/> je identitet prijavljenog korisnika; mora pripadati
/// nastavnom osoblju izvođenja materijala (ST-005). Izvođenje se ne šalje u zahtevu, nego se
/// čita iz samog materijala, pa se pravo ne može proveriti nad pogrešnim izvođenjem.
/// <paramref name="TargetFolderId"/> je odredišna fascikla; <c>null</c> znači koren izvođenja.
/// </summary>
public sealed record MoveMaterialToFolderCommand(
    Guid RequestingUserId,
    Guid MaterialId,
    Guid? TargetFolderId);
