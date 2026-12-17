using System;
using System.Collections.Generic;
using Domain.Courses;

namespace Infrastructure.Courses;

public sealed class InMemoryCourseStore
{
    internal Dictionary<Guid, Course> CoursesById { get; } = new();

    internal object SyncRoot { get; } = new();
}
