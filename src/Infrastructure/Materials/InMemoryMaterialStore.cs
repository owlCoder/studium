using Domain.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Zajednički memorijski podaci za fascikle i materijale (ST-009, ST-010), sa jednim zaključavanjem.
/// <see cref="InMemoryMaterialFolderRepository"/> i <see cref="InMemoryMaterialRepository"/> nad istim
/// skladištem proveravaju i menjaju podatke nedeljivo, pa materijal ne može da ostane u fascikli koju
/// je istovremeni zahtev uklonio (US-10). U bazi bi to radio strani ključ sa <c>ON DELETE RESTRICT</c>.
/// </summary>
public sealed class InMemoryMaterialStore
{
    /// <summary>Drži se oko svakog čitanja i izmene podataka ispod.</summary>
    internal object Gate { get; } = new();

    internal Dictionary<Guid, MaterialFolder> Folders { get; } = new();

    internal Dictionary<Guid, Material> Materials { get; } = new();

    /// <summary>
    /// Da li je odredište koren izvođenja ili fascikla tog izvođenja.
    /// Poziva se samo unutar zaključavanja.
    /// </summary>
    internal bool IsFolderOnOffering(Guid folderId, Guid courseOfferingId) =>
        folderId == MaterialFolder.RootId
        || (Folders.TryGetValue(folderId, out var folder) && folder.CourseOfferingId == courseOfferingId);
}
