namespace Application.Access;

/// <summary>
/// Čita ulogu prijavljenog korisnika (ST-018, KT2 US-16), da bi pretraga znala
/// koja pravila pristupa važe za njega. Ne baca izuzetke: nepoznat korisnik je student,
/// pa vidi samo objavljen sadržaj predmeta na koje je upisan.
/// </summary>
public interface IUserRoleReader
{
    Task<UserRole> GetRoleAsync(Guid userId, CancellationToken cancellationToken = default);
}
