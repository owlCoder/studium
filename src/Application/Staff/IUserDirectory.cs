using Application.Access;

namespace Application.Staff;

public sealed record UserInfo(
    Guid Id,
    string Username,
    string FirstName,
    string LastName,
    UserRole Role,
    bool IsActive);

public interface IUserDirectory
{
    Task<UserInfo?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
