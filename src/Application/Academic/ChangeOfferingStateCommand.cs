using Application.Access;
using Domain.Academic;

namespace Application.Academic;

public sealed record ChangeOfferingStateCommand(
    UserContext RequestedBy,
    Guid OfferingId,
    OfferingState NewState);
