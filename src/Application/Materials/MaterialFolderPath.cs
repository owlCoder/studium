namespace Application.Materials;

/// <summary>
/// Putanja od korena izvođenja do jedne fascikle (ST-010, US-12), npr. koren › Vežbe › Vežba 1.
/// Računa se samo iz zadate strukture, pa sadrži isključivo nivoe koje ta struktura prikazuje.
/// </summary>
public static class MaterialFolderPath
{
    /// <summary>
    /// Vraća fascikle od korena do tražene, uključujući obe; za koren (<see cref="Guid.Empty"/>)
    /// putanja ima samo koren. Neuspeh (vrednost je prazna lista): <c>fascikla.nije_pronadjena</c>
    /// ako fascikle nema u zadatoj strukturi.
    /// </summary>
    public static MaterialResult<IReadOnlyList<MaterialFolderNode>> Find(MaterialFolderNode root, Guid folderId)
    {
        if (root.Id == folderId)
            return MaterialResult<IReadOnlyList<MaterialFolderNode>>.Success([root]);

        foreach (var folder in root.Folders)
        {
            var rest = Find(folder, folderId);
            if (rest.IsSuccess)
                return MaterialResult<IReadOnlyList<MaterialFolderNode>>.Success([root, .. rest.Value]);
        }

        return MaterialResult<IReadOnlyList<MaterialFolderNode>>.Failure(
            "fascikla.nije_pronadjena", "Fascikla ne postoji.", []);
    }
}
