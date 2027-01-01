using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Sastavlja stablo od fascikli i materijala jednog izvođenja (ST-010, US-04).
/// Na svakom nivou prvo idu fascikle, pa materijali; i jedni i drugi po svom redosledu (US-09), pa po nazivu.
/// Materijal je u svojoj fascikli, a bez fascikle je u korenu (US-05).
/// </summary>
public static class MaterialStructureTree
{
    /// <summary>
    /// Vraća koren stabla. Neuspeh <c>struktura.neispravna</c>: neka fascikla ne može
    /// da se poveže sa korenom (nepostojeća nadređena fascikla, ciklus, ponovljen identifikator)
    /// ili je materijal u fascikli koje nema među zadatim fasciklama.
    /// Tada se ništa ne prikazuje, da sadržaj ne bi nestao bez objašnjenja.
    /// </summary>
    public static MaterialResult<MaterialFolderNode> Build(
        IReadOnlyList<MaterialFolder> folders,
        IReadOnlyList<Material> materials)
    {
        // Jedinstveni identifikatori garantuju da se rekurzija završava i kada podaci sadrže ciklus.
        var folderIds = folders.Select(f => f.Id).ToHashSet();
        if (folderIds.Count != folders.Count || folderIds.Contains(MaterialFolder.RootId))
            return Invalid();

        // Koren ima identifikator MaterialFolder.RootId; u njemu su fascikle bez nadređene i materijali bez fascikle.
        var foldersByParent = folders.ToLookup(f => f.ParentFolderId);
        var materialsByFolder = materials.ToLookup(m => m.FolderId);

        if (materialsByFolder.Any(group => group.Key != MaterialFolder.RootId && !folderIds.Contains(group.Key)))
            return Invalid();

        var root = BuildNode(MaterialFolder.RootId, string.Empty, foldersByParent, materialsByFolder);

        // Fascikla koja nije dostupna iz korena (nepoznata nadređena ili ciklus) nije ušla u stablo.
        return CountFolders(root) == folders.Count
            ? MaterialResult<MaterialFolderNode>.Success(root)
            : Invalid();
    }

    private static MaterialFolderNode BuildNode(
        Guid id,
        string name,
        ILookup<Guid, MaterialFolder> foldersByParent,
        ILookup<Guid, Material> materialsByFolder) =>
        new(
            id,
            name,
            foldersByParent[id]
                .OrderBy(f => f.SortOrder)
                .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(f => f.Id)
                .Select(f => BuildNode(f.Id, f.Name, foldersByParent, materialsByFolder))
                .ToArray(),
            materialsByFolder[id]
                .OrderBy(m => m.SortOrder)
                .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(m => m.Id)
                .Select(m => new StaffMaterialListItem(m.Id, m.Name, m.PublicationState))
                .ToArray());

    private static int CountFolders(MaterialFolderNode node) =>
        node.Folders.Sum(f => 1 + CountFolders(f));

    private static MaterialResult<MaterialFolderNode> Invalid() =>
        MaterialResult<MaterialFolderNode>.Failure(
            "struktura.neispravna",
            "Struktura fascikli je neispravna.",
            MaterialFolderNode.Empty);
}
