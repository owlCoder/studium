using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Odredište u numerisanoj listi: koren izvođenja ili jedna fascikla (ST-010, US-05 i US-06).
/// Redni broj odredišta je njegovo mesto u listi; koren je uvek prvi (redni broj 0).
/// </summary>
public sealed class MaterialFolderDestination
{
    private const string RootName = "Koren izvođenja";

    private MaterialFolderDestination(Guid folderId, string name, string label)
    {
        FolderId = folderId;
        Name = name;
        Label = label;
    }

    /// <summary><see cref="MaterialFolder.RootId"/> je koren izvođenja.</summary>
    public Guid FolderId { get; }

    public string Name { get; }

    /// <summary>Naziv uvučen prema nivou, za prikaz u listi.</summary>
    public string Label { get; }

    public static readonly MaterialFolderDestination Root = new(MaterialFolder.RootId, RootName, RootName);

    /// <summary>
    /// Koren i sve fascikle strukture, istim redom kao u prikazu strukture (US-04);
    /// podfascikle su uvučene ispod nadređene.
    /// </summary>
    public static IReadOnlyList<MaterialFolderDestination> ListFrom(MaterialFolderNode root)
    {
        var destinations = new List<MaterialFolderDestination> { Root };
        AddFolders(root, string.Empty, destinations);
        return destinations;
    }

    private static void AddFolders(
        MaterialFolderNode node,
        string indent,
        List<MaterialFolderDestination> destinations)
    {
        foreach (var folder in node.Folders)
        {
            destinations.Add(new MaterialFolderDestination(folder.Id, folder.Name, indent + folder.Name));
            AddFolders(folder, indent + "    ", destinations);
        }
    }
}
