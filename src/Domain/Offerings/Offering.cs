namespace Domain.Offerings;

/// <summary>
/// Izvođenje predmeta: kataloški predmet u konkretnoj akademskoj godini (US-7.1).
/// Model samo čuva stanje; ulaz proverava slučaj upotrebe koji izvođenje pravi.
/// </summary>
public sealed class Offering
{
    public Guid Id { get; }
    public Guid CourseId { get; }
    public string AcademicYear { get; }

    public Offering(Guid id, Guid courseId, string academicYear)
    {
        Id = id;
        CourseId = courseId;
        AcademicYear = academicYear;
    }
}
