using Domain.Materials;

namespace Application.Materials;

/// <summary>
/// Sastavlja stablo od fascikli i materijala jednog izvođenja (ST-010, US-04).
/// Na svakom nivou fascikle idu po redosledu, pa po nazivu, a materijali po nazivu.
/// Svi materijali su u korenu dok se ne uradi smeštanje materijala u fasciklu (US-05).
/// </summary>
public static class MaterialStructureTree
{
    /// <summary>
    /// Vraća koren stabla. Neuspeh <c>struktura.neispravna</c>: neka fascikla ne može
    /// da se poveže sa korenom (nepostojeća nadređena fascikla, ciklus, ponovljen identifikator).
    /// Tada se ništa ne prikazuje, da sadržaj ne bi nestao bez objašnjenja.
    /// </summary>
    public static MaterialResult<MaterialFolderNode> Build(
        IReadOnlyList<MaterialFolder> folders,
        IReadOnlyList<StaffMaterialListItem> materials)
    {
        // Jedinstveni identifikatori garantuju da se rekurzija završava i kada podaci sadrže ciklus.
        var folderIds = folders.Select(f => f.Id).ToHashSet();
        if (folderIds.Count != folders.Count || folderIds.Contains(Guid.Empty))
            return Invalid();

        // Koren ima identifikator Guid.Empty; fascikle bez nadređene su u njemu.
        var foldersByParent = folders.ToLookup(f => f.ParentFolderId ?? Guid.Empty);
        var root = BuildNode(Guid.Empty, string.Empty, foldersByParent) with
        {
            Materials = materials
                .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(m => m.Id)
                .ToArray()
        };

        // Fascikla koja nije dostupna iz korena (nepoznata nadređena ili ciklus) nije ušla u stablo.
        return CountFolders(root) == folders.Count
            ? MaterialResult<MaterialFolderNode>.Success(root)
            : Invalid();
    }

    private static MaterialFolderNode BuildNode(
        Guid id,
        string name,
        ILookup<Guid, MaterialFolder> foldersByParent) =>
        new(
            id,
            name,
            foldersByParent[id]
                .OrderBy(f => f.SortOrder)
                .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(f => f.Id)
                .Select(f => BuildNode(f.Id, f.Name, foldersByParent))
                .ToArray(),
            []);

    private static int CountFolders(MaterialFolderNode node) =>
        node.Folders.Sum(f => 1 + CountFolders(f));

    private static MaterialResult<MaterialFolderNode> Invalid() =>
        MaterialResult<MaterialFolderNode>.Failure(
            "struktura.neispravna",
            "Struktura fascikli je neispravna.",
            MaterialFolderNode.Empty);
}
