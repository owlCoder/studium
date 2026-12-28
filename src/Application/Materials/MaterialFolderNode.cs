using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Čvor stabla strukture: fascikla sa podfasciklama i materijalima (ST-010, US-04).
/// Koren izvođenja je isti takav čvor, bez naziva i sa identifikatorom <see cref="MaterialFolder.RootId"/>.
/// </summary>
public sealed class MaterialFolderNode
{
    public MaterialFolderNode(
        Guid id,
        string name,
        IReadOnlyList<MaterialFolderNode> folders,
        IReadOnlyList<StaffMaterialListItem> materials)
    {
        Id = id;
        Name = name;
        Folders = folders;
        Materials = materials;
    }

    /// <summary>Prazan koren; rezultat ga nosi i kod neuspeha (ADR-0005).</summary>
    public static readonly MaterialFolderNode Empty = new(MaterialFolder.RootId, string.Empty, [], []);

    public Guid Id { get; }
    public string Name { get; }
    public IReadOnlyList<MaterialFolderNode> Folders { get; }
    public IReadOnlyList<StaffMaterialListItem> Materials { get; }

    public bool IsEmpty => Folders.Count == 0 && Materials.Count == 0;
}
