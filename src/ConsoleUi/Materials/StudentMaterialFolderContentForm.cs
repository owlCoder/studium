using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz sadržaja jedne fascikle za studenta, sa putanjom iznad sadržaja (ST-010, US-12).
/// Putanja se računa iz strukture koju vraća <see cref="GetMaterialStructureForStudentHandler"/>,
/// pa ima samo nivoe dostupne studentu. Uz materijal nema stanja objave, jer student vidi samo objavljene.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo i vidljivost određuje taj handler,
/// a kretanje vodi <see cref="MaterialFolderBrowser"/>. Detalje materijala otvara
/// <see cref="StudentMaterialStructureForm"/>.
/// </summary>
public sealed class StudentMaterialFolderContentForm
{
    private readonly GetMaterialStructureForStudentHandler _handler;
    private readonly MaterialFolderBrowser _browser;
    private readonly TextWriter _output;

    public StudentMaterialFolderContentForm(
        GetMaterialStructureForStudentHandler handler,
        MaterialFolderBrowser browser,
        TextWriter output)
    {
        _handler = handler;
        _browser = browser;
        _output = output;
    }

    /// <summary>
    /// Struktura se učitava jednom. Vraća poslednju prikazanu fasciklu, a kod neuspeha ispisuje razlog
    /// i vraća grešku iz <see cref="GetMaterialStructureForStudentHandler"/>.
    /// </summary>
    public async Task<MaterialResult<MaterialFolderNode>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var structure = await _handler.HandleAsync(
            new GetMaterialStructureForStudentQuery(requestingUserId, courseOfferingId),
            cancellationToken);

        if (structure.IsFailure)
        {
            _output.WriteLine($"Sadržaj fascikle nije dostupan: {structure.Error.Message}");
            return structure;
        }

        return _browser.Browse(structure.Value, material => material.Name);
    }
}
