using Domain.Common;

namespace Domain.Users;

public sealed partial class User
{
    public Guid Id { get; }
    public string FirstName { get; }
    public string LastName { get; }
    public string Username { get; }
    public string? Email { get; private set; }
    public UserRole Role { get; private set; }

   
    internal User(
        Guid id,
        string firstName,
        string lastName,
        string username,
        UserRole role,
        string? email = null)
    {
        Id = id;
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Username = NormalizeUsername(username);
        Role = role;
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
    }

    public static Result<User> Create(
        Guid id,
        string firstName,
        string lastName,
        string username,
        UserRole role,
        string? email = null)
    {
        if (id == Guid.Empty)
        {
            return Result<User>.Failure(UserErrorCodes.UserIdRequired);
        }
        if (string.IsNullOrWhiteSpace(firstName))
        {
            return Result<User>.Failure(UserErrorCodes.FirstNameRequired);
        }
        if (string.IsNullOrWhiteSpace(lastName))
        {
            return Result<User>.Failure(UserErrorCodes.LastNameRequired);
        }
        if (!Enum.IsDefined(role))
        {
            return Result<User>.Failure(UserErrorCodes.RoleInvalid);
        }
        if (string.IsNullOrWhiteSpace(username))
        {
            return Result<User>.Failure(UserErrorCodes.UsernameRequired);
        }
        if (!string.IsNullOrWhiteSpace(email) && !EmailFormat.IsValid(email.Trim().ToLowerInvariant()))
        {
            return Result<User>.Failure(UserErrorCodes.EmailInvalid);
        }

        return Result<User>.Success(new User(id, firstName, lastName, username, role, email));
    }

    public static string NormalizeUsername(string username)
    {
        return username.Trim().ToLowerInvariant();
    }
}
