using Application.Access;

namespace Application.Academic;

public sealed record CreateCourseOfferingCommand(
    UserContext RequestedBy,
    Guid CourseId,
    Guid AcademicYearId);
