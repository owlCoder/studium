namespace Domain.Users;

public sealed partial class User
{
    public Guid Id { get; }
    public string FirstName { get; }
    public string LastName { get; }
    public string Username { get; }
    public string? Email { get; private set; }
    public UserRole Role { get; private set; }

    public User(
        Guid id,
        string firstName,
        string lastName,
        string username,
        UserRole role,
        string? email = null)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("ID korisnika ne smije biti prazan.", nameof(id));
        }
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("Ime je obavezno.", nameof(firstName));
        }
        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("Prezime je obavezno.", nameof(lastName));
        }
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(
                nameof(role),
                "Nepoznata uloga korisnika.");
        }

        Id = id;
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Username = NormalizeUsername(username);
        Role = role;

        if (!string.IsNullOrWhiteSpace(email))
        {
            UpdateEmail(email);
        }
    }

    public static string NormalizeUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Korisničko ime je obavezno.", nameof(username));
        }

        return username.Trim().ToLowerInvariant();
    }
}
