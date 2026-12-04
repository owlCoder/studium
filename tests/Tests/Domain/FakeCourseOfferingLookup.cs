
using System;
using System.Collections.Generic;
using Domain.Courses;

namespace Tests.Domain;

public sealed class FakeCourseOfferingLookup : ICourseOfferingLookup
{
    private readonly HashSet<Guid> _coursesWithOfferings = new();

    public void AddOffering(Guid courseId) => _coursesWithOfferings.Add(courseId);

    public bool HasOfferings(Guid courseId) => _coursesWithOfferings.Contains(courseId);
}
