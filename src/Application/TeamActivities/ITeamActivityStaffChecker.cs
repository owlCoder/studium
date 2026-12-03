namespace Application.TeamActivities;

/// <summary>
/// Port za proveru da li korisnik pripada nastavnom osoblju konkretnog izvođenja,
/// iz ugla timskih aktivnosti (ST-021). Namerno je odvojen od provere koju koriste
/// nastavni materijali (ST-009), pa izmene jednog modula ne menjaju drugi; oba porta
/// imaju potpis koji odgovara <c>ITeachingStaffQueries.IsStaffOnOfferingAsync</c>
/// tima ST-005, da se po integraciji povežu adapterima bez promene ugovora.
/// Implementacije ne bacaju izuzetke za očekivane ishode; otkazivanje može da se
/// vrati kao <c>false</c> ili kao <see cref="OperationCanceledException"/>, a
/// slučaj upotrebe ga prepoznaje po tokenu.
/// </summary>
public interface ITeamActivityStaffChecker
{
    /// <returns>
    /// <c>true</c> samo ako korisnik ima aktivno angažovanje na tom izvođenju;
    /// u svakom drugom slučaju (nepoznat korisnik, drugo izvođenje, uklonjeno
    /// angažovanje, otkazan zahtev) <c>false</c>.
    /// </returns>
    Task<bool> IsStaffOnOfferingAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default);
}
