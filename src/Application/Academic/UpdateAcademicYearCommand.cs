using Application.Access;

namespace Application.Academic;

public sealed record UpdateAcademicYearCommand(
    UserContext RequestedBy,
    Guid Id,
    string Label,
    DateTime StartsAt,
    DateTime EndsAt);
