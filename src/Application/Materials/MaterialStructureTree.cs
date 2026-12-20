using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Sastavlja stablo od fascikli i materijala jednog izvođenja (ST-010, US-04).
/// Na svakom nivou fascikle idu po redosledu, pa po nazivu, a materijali po nazivu.
/// </summary>
public static class MaterialStructureTree
{
    /// <summary>
    /// Vraća koren stabla. Neuspeh <c>struktura.neispravna</c>: neka fascikla ili materijal ne može
    /// da se poveže sa korenom (nepostojeća nadređena fascikla, ciklus, ponovljen identifikator).
    /// Tada se ništa ne prikazuje, da sadržaj ne bi nestao bez objašnjenja.
    /// </summary>
    public static MaterialResult<MaterialFolderNode> Build(
        MaterialStructureData structure,
        IReadOnlyList<StaffMaterialListItem> materials)
    {
        // Jedinstveni identifikatori garantuju da se rekurzija završava i kada podaci sadrže ciklus.
        var folderIds = structure.Folders.Select(f => f.Id).ToHashSet();
        if (folderIds.Count != structure.Folders.Count || folderIds.Contains(Guid.Empty))
            return Invalid();

        // Materijal bez rasporeda dobija Guid.Empty, a to je koren.
        var folderOfMaterial = structure.Placements.ToLookup(p => p.MaterialId, p => p.FolderId);
        var foldersByParent = structure.Folders.ToLookup(f => f.ParentFolderId ?? Guid.Empty);
        var materialsByFolder = materials.ToLookup(m => folderOfMaterial[m.Id].FirstOrDefault());

        var root = BuildNode(Guid.Empty, string.Empty, foldersByParent, materialsByFolder);

        return CountFolders(root) == structure.Folders.Count && CountMaterials(root) == materials.Count
            ? MaterialResult<MaterialFolderNode>.Success(root)
            : Invalid();
    }

    private static MaterialFolderNode BuildNode(
        Guid id,
        string name,
        ILookup<Guid, MaterialFolder> foldersByParent,
        ILookup<Guid, StaffMaterialListItem> materialsByFolder) =>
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
                .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(m => m.Id)
                .ToArray());

    private static int CountFolders(MaterialFolderNode node) =>
        node.Folders.Sum(f => 1 + CountFolders(f));

    private static int CountMaterials(MaterialFolderNode node) =>
        node.Materials.Count + node.Folders.Sum(CountMaterials);

    private static MaterialResult<MaterialFolderNode> Invalid() =>
        MaterialResult<MaterialFolderNode>.Failure(
            "struktura.neispravna",
            "Struktura fascikli je neispravna.",
            MaterialFolderNode.Empty);
}
