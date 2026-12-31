namespace Domain.Materials;

/// <summary>
/// Pravilo strukture fascikli (ST-010, US-08): fascikla ne može postati sopstveni potomak.
/// </summary>
public static class MaterialFolderHierarchy
{
    /// <summary>
    /// Da li je odredište sama fascikla ili neka fascikla ispod nje, na bilo kom nivou.
    /// Od odredišta se ide naviše ka korenu: ako se usput naiđe na fasciklu, odredište je u njoj.
    /// Koren nije ni u jednoj fascikli, pa je za njega odgovor uvek <c>false</c>.
    /// </summary>
    public static bool IsSelfOrDescendant(
        IEnumerable<MaterialFolder> folders,
        Guid folderId,
        Guid targetFolderId)
    {
        var parents = folders.ToDictionary(f => f.Id, f => f.ParentFolderId);
        var visited = new HashSet<Guid>();
        var current = targetFolderId;

        // Skup posećenih prekida petlju i kada podaci već sadrže ciklus.
        while (current != MaterialFolder.RootId && visited.Add(current))
        {
            if (current == folderId)
                return true;

            current = parents.GetValueOrDefault(current, MaterialFolder.RootId);
        }

        return false;
    }
}
