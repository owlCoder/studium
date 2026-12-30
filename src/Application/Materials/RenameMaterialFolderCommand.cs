namespace Application.Materials;

/// <summary>
/// Zahtev za preimenovanje fascikle (ST-010, preimenovanje foldera).
/// <see cref="RequestingUserId"/> je identitet prijavljenog korisnika; mora pripadati
/// nastavnom osoblju izvođenja kome fascikla pripada (ST-005). Izvođenje se ne šalje u zahtevu,
/// nego se čita iz same fascikle, pa se pravo ne može proveriti nad pogrešnim izvođenjem.
/// </summary>
public sealed class RenameMaterialFolderCommand
{
    public RenameMaterialFolderCommand(
        Guid requestingUserId,
        Guid folderId,
        string newName)
    {
        RequestingUserId = requestingUserId;
        FolderId = folderId;
        NewName = newName;
    }

    public Guid RequestingUserId { get; }
    public Guid FolderId { get; }
    public string NewName { get; }
}
