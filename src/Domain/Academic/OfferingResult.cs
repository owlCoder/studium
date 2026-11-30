namespace Domain.Academic;

/// <summary>
/// Ishod operacije nad izvođenjem (ST-004): uspeh ili neuspeh sa porukom.
/// Koristi se umesto izuzetaka, da kršenje poslovnog pravila ne prekida program.
/// </summary>
public sealed record OfferingResult(bool IsSuccess, string? Error, Guid? OfferingId)
{
    public static OfferingResult Success() => new(true, null, null);

    public static OfferingResult Success(Guid offeringId) => new(true, null, offeringId);

    public static OfferingResult Failure(string error) => new(false, error, null);
}
