namespace Application.Home;


public sealed class AreaAccessDto
{
    public AreaAccessDto() { }

    public AreaAccessDto(Guid offeringId, string courseName, string academicYear, string area)
    {
        OfferingId = offeringId;
        CourseName = courseName;
        AcademicYear = academicYear;
        Area = area;
    }

    public Guid OfferingId { get; init; }
    public string CourseName { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;
    public string Area { get; init; } = string.Empty;
}
