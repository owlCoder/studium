namespace Application.TeamActivities;

/// <summary>
/// Izvođenje predmeta kome timska aktivnost pripada. Oznaku iz URL-a razrešava
/// <see cref="ITeamActivityContextReader"/>, pa slučaj upotrebe ne zna kako je oznaka
/// nastala; identifikator izvođenja se dalje predaje ST-007 zapisu aktivnosti.
/// </summary>
public sealed record TeamActivityContext(Guid OfferingId);
