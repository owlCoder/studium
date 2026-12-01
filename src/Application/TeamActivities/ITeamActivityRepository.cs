using Domain.TeamActivities;

namespace Application.TeamActivities;

/// <summary>
/// Port za čuvanje i čitanje timskih aktivnosti. Memorijski adapter je demonstracioni;
/// trajno skladište treba da zameni implementaciju bez izmene slučajeva upotrebe.
/// Implementacije ne bacaju izuzetke; neuspeh i otkazivanje vraćaju se kao
/// <see cref="TeamActivityAddResult"/> odnosno <see cref="TeamActivityListResult"/>.
/// </summary>
public interface ITeamActivityRepository
{
    /// <summary>
    /// Čuva timsku aktivnost. <c>null</c> se prijavljuje kao
    /// <see cref="TeamActivityAddStatus.InvalidActivity"/>, a otkazan zahtev kao
    /// <see cref="TeamActivityAddStatus.Canceled"/>.
    /// </summary>
    Task<TeamActivityAddResult> AddAsync(
        TeamActivity? activity,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Vraća sve timske aktivnosti. Otkazan zahtev daje
    /// <see cref="TeamActivityListStatus.Canceled"/> sa praznom kolekcijom.
    /// </summary>
    Task<TeamActivityListResult> ListAsync(CancellationToken cancellationToken = default);
}
