using Application.Access;

namespace Application.Academic;

public sealed record CreateAcademicYearCommand(
    UserContext RequestedBy,
    string Label,
    DateTime StartsAt,
    DateTime EndsAt);
