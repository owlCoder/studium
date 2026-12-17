namespace Application.Enrollments;
/// <summary>Izvođenje na koje je student upisan, onako kako ga vidi početna strana (US-7.1).</summary>
public sealed class EnrolledOfferingDto
{
    public EnrolledOfferingDto() { }

    public EnrolledOfferingDto(Guid offeringId, string courseName, string academicYear)
    {
        OfferingId = offeringId;
        CourseName = courseName;
        AcademicYear = academicYear;
    }

    public Guid OfferingId { get; init; }
    public string CourseName { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;
}
