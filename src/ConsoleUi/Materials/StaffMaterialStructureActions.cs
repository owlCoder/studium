using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Izvršava radnju izabranu u prikazu strukture za nastavnika (ST-010): za svaku radnju poziva njenu
/// formu, posebno za fasciklu i za materijal. Unos, ispis ishoda i potvrdu vodi ta forma, a pravo
/// pristupa (ST-005) i poslovna pravila proverava njen slučaj upotrebe.
/// Izdvojeno je iz <see cref="StaffMaterialStructureForm"/>, koja samo prikazuje stablo i čita izbor.
/// </summary>
public sealed class StaffMaterialStructureActions
{
    private readonly CreateMaterialFolderForm _createFolderForm;
    private readonly RenameMaterialFolderForm _renameFolderForm;
    private readonly RemoveMaterialFolderForm _removeFolderForm;
    private readonly ReorderMaterialFolderForm _reorderFolderForm;
    private readonly MoveMaterialFolderForm _moveFolderForm;
    private readonly ReorderMaterialForm _reorderMaterialForm;
    private readonly MoveMaterialForm _moveMaterialForm;

    public StaffMaterialStructureActions(
        CreateMaterialFolderForm createFolderForm,
        RenameMaterialFolderForm renameFolderForm,
        RemoveMaterialFolderForm removeFolderForm,
        ReorderMaterialFolderForm reorderFolderForm,
        MoveMaterialFolderForm moveFolderForm,
        ReorderMaterialForm reorderMaterialForm,
        MoveMaterialForm moveMaterialForm)
    {
        _createFolderForm = createFolderForm;
        _renameFolderForm = renameFolderForm;
        _removeFolderForm = removeFolderForm;
        _reorderFolderForm = reorderFolderForm;
        _moveFolderForm = moveFolderForm;
        _reorderMaterialForm = reorderMaterialForm;
        _moveMaterialForm = moveMaterialForm;
    }

    /// <summary>Da li radnja postoji za stavku: materijal može samo da se pomeri i premesti.</summary>
    public static bool IsAvailable(StaffMaterialStructureChoice choice) =>
        choice.Entry.IsFolder
        || choice.Kind is StaffMaterialStructureActionKind.MoveUp
            or StaffMaterialStructureActionKind.MoveDown
            or StaffMaterialStructureActionKind.MoveTo;

    /// <summary>
    /// Izvršava radnju za koju važi <see cref="IsAvailable"/>. Posle uspešnog premeštanja ili kreiranja
    /// podfascikle odredište se dodaje u <paramref name="openFolders"/>, da bi se promena odmah videla.
    /// </summary>
    public Task RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        StaffMaterialStructureChoice choice,
        MaterialFolderNode root,
        ISet<Guid> openFolders,
        CancellationToken cancellationToken = default) =>
        choice.Entry.IsFolder
            ? RunForFolderAsync(requestingUserId, courseOfferingId, choice, root, openFolders, cancellationToken)
            : RunForMaterialAsync(requestingUserId, courseOfferingId, choice, openFolders, cancellationToken);

    private async Task RunForFolderAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        StaffMaterialStructureChoice choice,
        MaterialFolderNode root,
        ISet<Guid> openFolders,
        CancellationToken cancellationToken)
    {
        var folder = choice.Entry.Folder;

        switch (choice.Kind)
        {
            case StaffMaterialStructureActionKind.NewSubfolder:
                var created = await _createFolderForm.RunInFolderAsync(
                    requestingUserId, courseOfferingId, folder, cancellationToken);
                if (created.IsSuccess)
                    openFolders.Add(folder.Id);
                break;

            case StaffMaterialStructureActionKind.Rename:
                await _renameFolderForm.RunAsync(requestingUserId, folder.Id, cancellationToken);
                break;

            case StaffMaterialStructureActionKind.Remove:
                await _removeFolderForm.RunAsync(requestingUserId, folder, cancellationToken);
                break;

            case StaffMaterialStructureActionKind.MoveUp:
                await _reorderFolderForm.RunAsync(requestingUserId, folder, ReorderDirection.Up, cancellationToken);
                break;

            case StaffMaterialStructureActionKind.MoveDown:
                await _reorderFolderForm.RunAsync(requestingUserId, folder, ReorderDirection.Down, cancellationToken);
                break;

            case StaffMaterialStructureActionKind.MoveTo:
                var moved = await _moveFolderForm.RunAsync(requestingUserId, folder, root, cancellationToken);
                if (moved.IsSuccess)
                    openFolders.Add(moved.Value);
                break;
        }
    }

    private async Task RunForMaterialAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        StaffMaterialStructureChoice choice,
        ISet<Guid> openFolders,
        CancellationToken cancellationToken)
    {
        var material = choice.Entry;

        switch (choice.Kind)
        {
            case StaffMaterialStructureActionKind.MoveUp:
                await _reorderMaterialForm.RunAsync(
                    requestingUserId, material.Id, material.Name, ReorderDirection.Up, cancellationToken);
                break;

            case StaffMaterialStructureActionKind.MoveDown:
                await _reorderMaterialForm.RunAsync(
                    requestingUserId, material.Id, material.Name, ReorderDirection.Down, cancellationToken);
                break;

            case StaffMaterialStructureActionKind.MoveTo:
                var moved = await _moveMaterialForm.RunAsync(
                    requestingUserId, courseOfferingId, material.Id, cancellationToken);
                if (moved.IsSuccess)
                    openFolders.Add(moved.Value);
                break;
        }
    }
}
