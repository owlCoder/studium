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
    private readonly TextWriter _output;

    public StaffMaterialFolderContentForm(
        GetMaterialStructureForStaffHandler handler,
        MaterialFolderBrowser browser,
        TextWriter output)
    {
        _handler = handler;
        _browser = browser;
        _output = output;
    }

    /// <summary>
    /// Struktura se učitava jednom. Vraća poslednju prikazanu fasciklu, a kod neuspeha ispisuje razlog
    /// i vraća grešku iz <see cref="GetMaterialStructureForStaffHandler"/>.
    /// </summary>
    public async Task<MaterialResult<MaterialFolderNode>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var structure = await _handler.HandleAsync(
            new GetMaterialStructureForStaffQuery(requestingUserId, courseOfferingId),
            cancellationToken);

        if (structure.IsFailure)
        {
            _output.WriteLine($"Sadržaj fascikle nije dostupan: {structure.Error.Message}");
            return structure;
        }

        return _browser.Browse(
            structure.Value,
            material => $"{material.Name} — {StaffMaterialListForm.StateLabel(material.PublicationState)}");
    }
}
