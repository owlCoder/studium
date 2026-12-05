namespace Application.Submissions;

/// <summary>
/// Vraća ID prijavljenog studenta ili Guid.Empty ako nema studentskog identiteta.
/// </summary>
public interface ICurrentUser
{
    Task<Guid> GetStudentIdAsync();
}
