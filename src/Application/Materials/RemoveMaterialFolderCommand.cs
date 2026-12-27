namespace Application.Materials;

/// <summary>
/// Zahtev za uklanjanje fascikle (ST-010, US-10).
/// <see cref="RequestingUserId"/> je identitet prijavljenog korisnika; mora pripadati
/// nastavnom osoblju izvođenja kome fascikla pripada (ST-005). Izvođenje se ne šalje u zahtevu,
/// nego se čita iz same fascikle, pa se pravo ne može proveriti nad pogrešnim izvođenjem.
/// </summary>
public sealed class RemoveMaterialFolderCommand
{
    public RemoveMaterialFolderCommand(Guid requestingUserId, Guid folderId)
    {
        RequestingUserId = requestingUserId;
        FolderId = folderId;
    }

    public Guid RequestingUserId { get; }
    public Guid FolderId { get; }
}
