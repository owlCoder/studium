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

    public StudentMaterialFolderContentForm(
        GetMaterialStructureForStudentHandler handler,
        MaterialFolderBrowser browser)
    {
        _handler = handler;
        _browser = browser;
    }

    /// <summary>
    /// Vraća poslednju prikazanu fasciklu, a kod neuspeha grešku iz
    /// <see cref="GetMaterialStructureForStudentHandler"/>.
    /// </summary>
    public Task<MaterialResult<MaterialFolderNode>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default) =>
        _browser.BrowseAsync(
            () => _handler.HandleAsync(
                new GetMaterialStructureForStudentQuery(requestingUserId, courseOfferingId),
                cancellationToken),
            material => material.Name);
}
