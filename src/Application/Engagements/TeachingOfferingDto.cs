using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Staff;

namespace Application.Engagements;
public sealed class TeachingOfferingDto
{
    public TeachingOfferingDto() { }

    public TeachingOfferingDto(Guid offeringId, string courseName, string academicYear, Responsibility role)
    {
        OfferingId = offeringId;
        CourseName = courseName;
        AcademicYear = academicYear;
        Role = role;

    }

    public Guid OfferingId { get; init; }
    public string CourseName { get; init; } = string.Empty;
    public string AcademicYear { get; init; } = string.Empty;
    public Responsibility Role { get; init; } = Responsibility.Unknown;

    public string RoleName => Role.ToString();


}
