namespace Application.Access;

/// <summary>
/// Trenutni korisnik i njegova uloga (zajednički ugovor sa grane main, ST-002).
/// </summary>
public sealed record UserContext
{
    public UserContext(Guid userId, UserRole role)
    {
        UserId = userId;
        Role = role;
    }

    public Guid UserId { get; }
    public UserRole Role { get; }
}
