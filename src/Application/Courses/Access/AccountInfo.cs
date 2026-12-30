using Domain.Users;

namespace Application.Courses.Access;

/// <summary>
/// stanje naloga
/// </summary>
public sealed class AccountInfo
{
    public AccountInfo(Guid id, UserRole role, bool isActive, bool isActivated)
    {
        Id = id;
        Role = role;
        IsActive = isActive;
        IsActivated = isActivated;
    }

    public Guid Id { get; }
    public UserRole Role { get; }
    public bool IsActive { get; }
    public bool IsActivated { get; }
}
