using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>Radnja koju nastavnik bira slovom ispred rednog broja u prikazu strukture (ST-010).</summary>
public enum StaffMaterialStructureActionKind
{
    /// <summary>Bez slova: otvaranje ili zatvaranje fascikle.</summary>
    Toggle,
    NewSubfolder,
    Rename,
    Remove,
    MoveUp,
    MoveDown,
    MoveTo
}

/// <summary>Stavka na ekranu kojoj odgovara redni broj: fascikla ili materijal.</summary>
public sealed class StaffMaterialStructureEntry
{
    private StaffMaterialStructureEntry(Guid id, string name, bool isFolder, MaterialFolderNode folder)
    {
        Id = id;
        Name = name;
        IsFolder = isFolder;
        Folder = folder;
    }

    public static StaffMaterialStructureEntry ForFolder(MaterialFolderNode folder) =>
        new(folder.Id, folder.Name, isFolder: true, folder);

    public static StaffMaterialStructureEntry ForMaterial(StaffMaterialListItem material) =>
        new(material.Id, material.Name, isFolder: false, MaterialFolderNode.Empty);

    public Guid Id { get; }
    public string Name { get; }
    public bool IsFolder { get; }

    /// <summary>Izabrana fascikla; kod materijala je prazan čvor.</summary>
    public MaterialFolderNode Folder { get; }
}

/// <summary>Izabrana stavka i radnja nad njom.</summary>
public sealed class StaffMaterialStructureChoice
{
    public StaffMaterialStructureChoice(StaffMaterialStructureEntry entry, StaffMaterialStructureActionKind kind)
    {
        Entry = entry;
        Kind = kind;
    }

    /// <summary>Prazan izbor koji rezultat nosi kod neuspeha (ADR-0005).</summary>
    public static readonly StaffMaterialStructureChoice Empty = new(
        StaffMaterialStructureEntry.ForFolder(MaterialFolderNode.Empty), StaffMaterialStructureActionKind.Toggle);

    public StaffMaterialStructureEntry Entry { get; }
    public StaffMaterialStructureActionKind Kind { get; }
}
