namespace Domain.Dashboard;

public sealed class SupportedActivityType
{
    public string Code { get; }
    public FunctionalArea Area { get; }
    public string LinkTemplate { get; }

    public SupportedActivityType(string code, FunctionalArea area, string linkTemplate)
    {
        Code = Normalize(code);
        Area = area;
        LinkTemplate = linkTemplate.Trim();
    }

    public string BuildLink(Guid offeringId, Guid itemId)
    {
        return LinkTemplate
            .Replace("{offeringId}", offeringId.ToString(), StringComparison.Ordinal)
            .Replace("{itemId}", itemId.ToString(), StringComparison.Ordinal);
    }

    internal static string Normalize(string code) => code.Trim().ToLowerInvariant();
}
