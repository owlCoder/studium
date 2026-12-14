namespace Application.Access;

/// <summary>
/// Ko izvršava operaciju: identitet i uloga prijavljenog korisnika (ST-018, US-6).
/// Ne baca izuzetke: korisnik bez id-a ili sa nepoznatom ulogom ima
/// <see cref="IsValid"/> = false i pravila pristupa mu ništa ne dozvoljavaju.
/// </summary>
public sealed record UserContext
{
    public Guid UserId { get; }
    public UserRole Role { get; }

    /// <summary>
    /// Da li je korisnik zadat i ima poznatu ulogu.
    /// </summary>
    public bool IsValid => UserId != Guid.Empty && Enum.IsDefined(Role);

    public UserContext(Guid userId, UserRole role)
    {
        UserId = userId;
        Role = role;
    }
}
