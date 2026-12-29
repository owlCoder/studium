using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz sadržaja jedne fascikle za nastavnika, sa putanjom iznad sadržaja (ST-010, US-12).
/// Za razliku od <see cref="StaffMaterialStructureForm"/>, koja prikazuje celo stablo, ovde se vidi
/// samo trenutna fascikla. Uz materijal stoji oznaka stanja (nacrt, objavljen, povučen).
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo proverava
/// <see cref="GetMaterialStructureForStaffHandler"/>, a kretanje vodi <see cref="MaterialFolderBrowser"/>.
/// </summary>
public sealed class StaffMaterialFolderContentForm
{
    private readonly GetMaterialStructureForStaffHandler _handler;
    private readonly MaterialFolderBrowser _browser;

    public StaffMaterialFolderContentForm(
        GetMaterialStructureForStaffHandler handler,
        MaterialFolderBrowser browser)
    {
        _handler = handler;
        _browser = browser;
    }

    /// <summary>
    /// Vraća poslednju prikazanu fasciklu, a kod neuspeha grešku iz
    /// <see cref="GetMaterialStructureForStaffHandler"/>.
    /// </summary>
    public Task<MaterialResult<MaterialFolderNode>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default) =>
        _browser.BrowseAsync(
            () => _handler.HandleAsync(
                new GetMaterialStructureForStaffQuery(requestingUserId, courseOfferingId),
                cancellationToken),
            material => $"{material.Name} — {StaffMaterialListForm.StateLabel(material.PublicationState)}");
}
