namespace Application.Home;


public sealed class HomeOfferingDto
{
    public HomeOfferingDto() { }

    public HomeOfferingDto(
        Guid offeringId,
        string courseName,
        string academicYear,
        string role,
        int openActivities,
        IReadOnlyList<HomeLinkDto> links)
    {
        OfferingId = offeringId;
        CourseName = courseName;
        AcademicYear = academicYear;
        Role = role;
        OpenActivities = openActivities;
        Links = links;
    }

    public Guid OfferingId { get; init; }
    public string CourseName { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;

    // Uloga na izvođenju koje korisnik predaje; prazan tekst kada je korisnik upisan kao student.
    public string Role { get; init; } = string.Empty;

    // Broj otvorenih obaveza studenta (US-7.9); 0 znači da nema bedža.
    public int OpenActivities { get; init; }

    public IReadOnlyList<HomeLinkDto> Links { get; init; } = Array.Empty<HomeLinkDto>();

    public string RoleLabel => RoleLabels.For(Role);

    public IReadOnlyList<OpenTaskLinkDto> OpenTasks { get; init; } = Array.Empty<OpenTaskLinkDto>();
}
