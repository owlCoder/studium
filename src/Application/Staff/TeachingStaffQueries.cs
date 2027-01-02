using Application.Access;
using Domain.Staff;

namespace Application.Staff;

// upiti o osoblju izvođenja, handleri ih koriste za proveru ko šta sme
public interface ITeachingStaffQueries
{
    // da li je korisnik aktivan član osoblja na tom izvođenju
    Task<bool> IsStaffOnOfferingAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default);

    // da li je korisnik odgovorni nastavnik tog izvođenja
    Task<bool> IsResponsibleTeacherAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default);

    // da li izvođenje ima odgovornog nastavnika
    Task<bool> HasResponsibleTeacherAsync(Guid offeringId, CancellationToken cancellationToken = default);

    // da li je korisnik aktivan administrator (po ulozi naloga, ne po izvođenju)
    Task<bool> IsAdministratorAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class TeachingStaffQueries : ITeachingStaffQueries
{
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;

    public TeachingStaffQueries(ITeachingAssignmentRepository assignments, IUserDirectory users)
    {
        _assignments = assignments;
        _users = users;
    }

    // true ako korisnik ima aktivno angažovanje na izvođenju i aktivan nalog
    public async Task<bool> IsStaffOnOfferingAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        // aktivna angažovanja na izvođenju, pa izdvajam angažovanja ovog korisnika
        var active = await _assignments.ListActiveByOfferingAsync(offeringId, cancellationToken);
        var mine = active.Where(a => a.UserId == userId).ToArray();

        // prazan niz znači da nije u osoblju
        if (mine.Length == 0)
        {
            return false;
        }

        // nalog mora da postoji i da bude aktivan
        var users = await _users.ListByIdAsync(userId, cancellationToken);
        return users.Count > 0 && users[0].IsActive;
    }

    // true ako je korisnik odgovorni nastavnik tog izvođenja i ima aktivan nalog
    public async Task<bool> IsResponsibleTeacherAsync(Guid userId, Guid offeringId, CancellationToken cancellationToken = default)
    {
        var active = await _assignments.ListActiveByOfferingAsync(offeringId, cancellationToken);
        var mine = active.Where(a => a.UserId == userId).ToArray();

        // mora da postoji angažovanje i uloga mora biti odgovorni nastavnik
        if (mine.Length == 0 || mine[0].Responsibility != Responsibility.ResponsibleTeacher)
        {
            return false;
        }

        var users = await _users.ListByIdAsync(userId, cancellationToken);
        return users.Count > 0 && users[0].IsActive;
    }

    // true ako na izvođenju postoji bar jedan aktivan odgovorni nastavnik
    public async Task<bool> HasResponsibleTeacherAsync(Guid offeringId, CancellationToken cancellationToken = default)
    {
        var list = await _assignments.ListActiveByOfferingAsync(offeringId, cancellationToken);
        return list.Any(a => a.Responsibility == Responsibility.ResponsibleTeacher);
    }

    // true ako nalog postoji, aktivan je i ima ulogu administratora
    public async Task<bool> IsAdministratorAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var users = await _users.ListByIdAsync(userId, cancellationToken);
        return users.Count > 0 && users[0].IsActive && users[0].Role == UserRole.Administrator;
    }
}
