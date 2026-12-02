using System;
using System.Collections.Generic;
using System.Linq;
using Domain.Courses;

namespace Infrastructure.Courses;

public sealed class InMemoryCourseOfferingLookup : ICourseOfferingLookup
{
    private readonly HashSet<Guid> _courseIdsWithActiveOfferings;

    public InMemoryCourseOfferingLookup(IEnumerable<Guid> courseIdsWithActiveOfferings)
    {
        _courseIdsWithActiveOfferings = courseIdsWithActiveOfferings.ToHashSet();
    }

    public bool HasActiveOfferings(Guid courseId)
    {
        return _courseIdsWithActiveOfferings.Contains(courseId);
    }
}
