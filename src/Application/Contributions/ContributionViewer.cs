namespace Application.Contributions;

/// <summary>
/// Ko pregleda doprinose. Pravi se isključivo na serveru, iz identiteta sesije i angažovanja
/// (<see cref="ViewerResolver"/>), nikad iz podataka koje šalje pozivalac.
/// </summary>
public sealed class ContributionViewer
{
    /// <param name="userId">ID prijavljenog korisnika (iz sesije).</param>
    /// <param name="teachingOfferingIds">Izvođenja na kojima je korisnik aktivno angažovan kao nastavno osoblje.</param>
    public ContributionViewer(Guid userId, IReadOnlyCollection<Guid> teachingOfferingIds)
    {
        UserId = userId;
        TeachingOfferingIds = teachingOfferingIds ?? Array.Empty<Guid>();
    }

    public Guid UserId { get; }

    public IReadOnlyCollection<Guid> TeachingOfferingIds { get; }

    /// <summary>Student ili korisnik bez angažovanja: vidi samo sopstvene doprinose.</summary>
    public static ContributionViewer Student(Guid userId) => new(userId, Array.Empty<Guid>());

    public bool IsTeachingStaff => TeachingOfferingIds.Count > 0;

    /// <summary>Da li je korisnik angažovan kao nastavno osoblje na zadatom izvođenju.</summary>
    public bool Teaches(Guid? offeringId) => offeringId is { } id && TeachingOfferingIds.Contains(id);
}
