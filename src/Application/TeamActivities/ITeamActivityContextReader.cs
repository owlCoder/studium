namespace Application.TeamActivities;

/// <summary>
/// Port koji razrešava oznaku iz URL-a u <see cref="TeamActivityContext"/>. Danas
/// memorijski adapter razrešava oznaku predmeta oblika <c>OZNAKA-xxxxx</c> preko
/// <c>ICourseReader</c>; kada ST-004 uvede izvođenja predmeta, dovoljno je zameniti
/// implementaciju porta, bez izmene domena, repozitorijuma i slučajeva upotrebe.
/// Implementacije ne bacaju izuzetke.
/// </summary>
public interface ITeamActivityContextReader
{
    /// <summary>
    /// Razrešava oznaku konteksta. Nepoznata oznaka daje
    /// <see cref="TeamActivityContextStatus.NotFound"/>, dvosmislena
    /// <see cref="TeamActivityContextStatus.Ambiguous"/>, a otkazan zahtev
    /// <see cref="TeamActivityContextStatus.Canceled"/>.
    /// </summary>
    Task<TeamActivityContextLookup> ResolveAsync(
        string? contextSlug,
        CancellationToken cancellationToken = default);
}
