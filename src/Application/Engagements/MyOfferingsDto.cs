using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Enrollments;

namespace Application.Engagements;

public sealed class MyOfferingsDto
{
    public MyOfferingsDto() { }

    public MyOfferingsDto(IReadOnlyList<TeachingOfferingDto> teaching, IReadOnlyList<EnrolledOfferingDto> enrolled)
    {
        Teaching = teaching;
        Enrolled = enrolled;

    }

    public IReadOnlyList<TeachingOfferingDto> Teaching { get; init; } = Array.Empty<TeachingOfferingDto>();
    public IReadOnlyList<EnrolledOfferingDto> Enrolled { get; init; } = Array.Empty<EnrolledOfferingDto>();

}

