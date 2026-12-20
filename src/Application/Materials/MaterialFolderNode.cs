namespace Application.Materials;

/// <summary>
/// Čvor stabla strukture: fascikla sa podfasciklama i materijalima (ST-010, US-04).
/// Koren izvođenja je isti takav čvor, bez naziva i sa identifikatorom <see cref="Guid.Empty"/>.
/// </summary>
public sealed record MaterialFolderNode(
    Guid Id,
    string Name,
    IReadOnlyList<MaterialFolderNode> Folders,
    IReadOnlyList<StaffMaterialListItem> Materials)
{
    /// <summary>Prazan koren; rezultat ga nosi i kod neuspeha (ADR-0005).</summary>
    public static readonly MaterialFolderNode Empty = new(Guid.Empty, string.Empty, [], []);

    public bool IsEmpty => Folders.Count == 0 && Materials.Count == 0;
}
