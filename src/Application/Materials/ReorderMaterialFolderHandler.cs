namespace Application.Materials;

/// <summary>
/// Pomera fasciklu za jedno mesto gore ili dole na njenom nivou (ST-010, US-09).
/// Redosled provera: otkazan zahtev, zatim fascikla mora postojati, zatim pravo pristupa
/// (korisnik mora pripadati nastavnom osoblju izvođenja fascikle, ST-005), pa pomeranje.
/// Susednu fasciklu bira repozitorijum, nedeljivo sa izmenom. Odbijen zahtev ne menja skladište.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka (ADR-0005):
/// <c>zahtev.otkazan</c>, <c>fascikla.nije_pronadjena</c>, <c>fascikla.pristup_odbijen</c>,
/// <c>fascikla.na_granici_nivoa</c> i greške repozitorijuma.
/// </summary>

public sealed class ReorderMaterialFolderHandler
{
    private readonly IMaterialFolderRepository _folders;
    private readonly IOfferingStaffChecker _staffChecker;

    public ReorderMaterialFolderHandler(IMaterialFolderRepository folders, IOfferingStaffChecker staffChecker)
    {
        _folders = folders;
        _staffChecker = staffChecker;
    }

    public async Task<MaterialResult<Unit>> HandleAsync (
            ReorderMaterialFolderCommand command,
            CancellationToken cancellationToken = default
        )
    {
        // Otkazan zahtev se proverava prvi, da se ne prijavi kao odbijen pristup.
        if (cancellationToken.IsCancellationRequested)
            return Failure("zahtev.otkazan", "Zahtev je otkazan.");

        // Fascikla mora postojati
        var found = await _folders.GetByIdAsync(command.FolderId, cancellationToken);
        if (found.IsFailure)
            return Failure(found.Error.Code, found.Error.Message);

        // Pravo pristupa
        var isStaff = command.RequestingUserId != Guid.Empty
           && await _staffChecker.IsStaffOnOfferingAsync(
               command.RequestingUserId,
               found.Value.CourseOfferingId,
               cancellationToken);

        if (!isStaff)
        {
            return Failure(
                "fascikla.pristup_odbijen",
                "Samo nastavno osoblje izvođenja može menjati redosled fascikli.");
        }

        return await _folders.ReorderAsync(found.Value.Id, command.Direction, cancellationToken);
    }

    private static MaterialResult<Unit> Failure(string code, string message) =>
        MaterialResult<Unit>.Failure(code, message, new Unit());
}
