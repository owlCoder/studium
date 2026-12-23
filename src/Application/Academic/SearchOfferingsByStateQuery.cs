using Application.Access;
using Domain.Academic;

namespace Application.Academic;

/// <summary>Zahtev za pretragu izvođenja po stanju: ko traži, koje stanje i da li se uključuju arhivirana.</summary>
public sealed record SearchOfferingsByStateQuery(
    UserContext RequestedBy,
    OfferingState State,
    bool IncludeArchived);
