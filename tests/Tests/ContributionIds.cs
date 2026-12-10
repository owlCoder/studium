namespace Tests;

/// <summary>
/// Pomoćnik za testove ST-026: čitljivi i ponovljivi Guid-ovi umesto nasumičnih.
/// <c>Of(10)</c> uvek daje isti ID, a <c>Of(0)</c> je <see cref="Guid.Empty"/>.
/// </summary>
internal static class ContributionIds
{
    public static Guid Of(int number)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(number);
        return number == 0 ? Guid.Empty : Guid.Parse($"{number:D8}-0000-0000-0000-000000000000");
    }
}
