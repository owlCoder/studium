using System;

namespace Domain.Courses;

public interface ICourseOfferingLookup
{
    bool HasOfferings(Guid courseId);
}
