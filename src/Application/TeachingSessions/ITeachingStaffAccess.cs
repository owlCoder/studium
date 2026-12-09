namespace Application.TeachingSessions;

/// <summary>
/// Da li korisnik predaje na izvođenju (ST-031, ST-032): nastavnik ili asistent sa aktivnim
/// angažovanjem baš na tom izvođenju. Samo takav korisnik unosi i menja termine i prisustvo
/// tog izvođenja i vidi spisak za prisustvo.
/// </summary>
public interface ITeachingStaffAccess
{
    /// <returns>
    /// <c>true</c> samo za aktivno angažovanje na tom izvođenju; za drugo izvođenje,
    /// uklonjeno angažovanje ili nepoznatog korisnika <c>false</c>.
    /// </returns>
    Task<bool> TeachesOfferingAsync(
        Guid userId,
        Guid offeringId,
        CancellationToken cancellationToken = default);
}
