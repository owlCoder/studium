using Application.Access;

namespace Application.Staff;

// podaci o nalogu koji ST-005 treba da zna (bez lozinke i heša)
public sealed record UserInfo(
    Guid Id,
    string Username,
    string FirstName,
    string LastName,
    UserRole Role,
    bool IsActive);

// imenik naloga, odavde saznajem ko je korisnik
public interface IUserDirectory
{
    // stara metoda, koriste je i tuđi handleri
    Task<UserInfo?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    // nova metoda za ST-005: lista sa tim nalogom, a ako ga nema lista je prazna
    Task<IReadOnlyList<UserInfo>> ListByIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
