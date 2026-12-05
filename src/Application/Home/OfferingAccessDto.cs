namespace Application.Home;


public sealed class OfferingAccessDto
{
    public OfferingAccessDto() { }

    public OfferingAccessDto(Guid offeringId, string courseName, string academicYear, string role)
    {
        OfferingId = offeringId;
        CourseName = courseName;
        AcademicYear = academicYear;
        Role = role;
    }

    public Guid OfferingId { get; init; }
    public string CourseName { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;

    // Uloga saradnika; prazan tekst kada predmet otvara student.
    public string Role { get; init; } = string.Empty;
}
