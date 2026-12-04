using Domain.Common;

namespace Domain.Offerings;

/// <summary>
/// Izvođenje predmeta: kataloški predmet u konkretnoj akademskoj godini (US-7.1).
/// Ispravnost proverava <see cref="Validate"/>; čitač izvođenja preskače neispravne zapise.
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

    public Result Validate()
    {
        if (Id == Guid.Empty)
        {
            return Result.Failure(OfferingErrorCodes.OfferingRequired);
        }
        if (CourseId == Guid.Empty)
        {
            return Result.Failure(OfferingErrorCodes.CourseRequired);
        }
        if (string.IsNullOrWhiteSpace(AcademicYear))
        {
            return Result.Failure(OfferingErrorCodes.AcademicYearRequired);
        }

        return Result.Success();
    }
}
