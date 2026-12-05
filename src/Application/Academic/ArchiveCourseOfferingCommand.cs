using Application.Access;

namespace Application.Academic;

public sealed record ArchiveCourseOfferingCommand(
    UserContext RequestedBy,
    Guid OfferingId);
