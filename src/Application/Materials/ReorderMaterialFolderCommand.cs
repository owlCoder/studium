namespace Application.Materials;

/// <summary>
/// Zahtev za pomeranje fascikle za jedno mesto gore ili dole na njenom nivou (ST-010, US-09).
/// Izvođenje i nivo se ne šalju, nego se čitaju iz same fascikle, pa se pravo
/// ne može proveriti nad pogrešnim izvođenjem (ST-005).
/// </summary>

public sealed class ReorderMaterialFolderCommand
{
    public ReorderMaterialFolderCommand(Guid requestingUserId, Guid folderId, ReorderDirection direction)
    {
        RequestingUserId = requestingUserId;
        FolderId = folderId;
        Direction = direction;
    }
    public Guid RequestingUserId { get; }
    public Guid FolderId { get; }
    public ReorderDirection Direction { get; }
}
