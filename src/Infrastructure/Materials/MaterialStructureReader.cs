using Application.Materials;
using Domain.Materials;

namespace Infrastructure.Materials;

/// <summary>
/// Čita strukturu izvođenja iz skladišta fascikli, nivo po nivo od korena (ST-010, US-04).
/// Raspored materijala se zadaje pri pravljenju, dok se ne uradi smeštanje materijala u fasciklu (US-05).
/// </summary>
public sealed class MaterialStructureReader : IMaterialStructureReader
{
    private readonly IMaterialFolderRepository _folders;
    private readonly IReadOnlyList<MaterialPlacement> _placements;

    public MaterialStructureReader(
        IMaterialFolderRepository folders,
        IReadOnlyList<MaterialPlacement> placements)
    {
        _folders = folders;
        _placements = placements;
    }

    public async Task<MaterialResult<MaterialStructureData>> GetByOfferingAsync(
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var folders = new List<MaterialFolder>();
        var parentIds = new Queue<Guid?>();
        parentIds.Enqueue(null); // koren izvođenja

        while (parentIds.TryDequeue(out var parentId))
        {
            var level = await _folders.ListByParentAsync(courseOfferingId, parentId, cancellationToken);
            if (level.IsFailure)
            {
                return MaterialResult<MaterialStructureData>.Failure(
                    level.Error.Code, level.Error.Message, MaterialStructureData.Empty);
            }

            foreach (var folder in level.Value)
            {
                folders.Add(folder);
                parentIds.Enqueue(folder.Id);
            }
        }

        return MaterialResult<MaterialStructureData>.Success(new MaterialStructureData(folders, _placements));
    }
}
