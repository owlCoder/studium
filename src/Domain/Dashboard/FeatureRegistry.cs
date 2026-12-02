using Domain.Common;
namespace Domain.Dashboard;


public sealed class FeatureRegistry
{
    private readonly Dictionary<string, SupportedActivityType> _byCode;

    public FeatureRegistry(IEnumerable<SupportedActivityType> supportedTypes)
    {
        _byCode = new Dictionary<string, SupportedActivityType>(StringComparer.Ordinal);
        foreach (var type in supportedTypes ?? Enumerable.Empty<SupportedActivityType>())
        {
            if (type is not null)
            {
                _byCode.TryAdd(type.Code, type);
            }
        }
    }

    public static Result<FeatureRegistry> Create(IEnumerable<SupportedActivityType>? supportedTypes)
    {
        var empty = new FeatureRegistry(Array.Empty<SupportedActivityType>());
        if (supportedTypes is null)
        {
            return Result<FeatureRegistry>.Fail(FeatureRegistryErrorCodes.ActivityTypesRequired, empty);
        }

        var codes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var type in supportedTypes)
        {
            if (type is null)
            {
                return Result<FeatureRegistry>.Fail(FeatureRegistryErrorCodes.ActivityTypeRequired, empty);
            }
            if (type.Code.Length == 0)
            {
                return Result<FeatureRegistry>.Fail(FeatureRegistryErrorCodes.ActivityCodeRequired, empty);
            }
            if (!Enum.IsDefined(type.Area))
            {
                return Result<FeatureRegistry>.Fail(FeatureRegistryErrorCodes.UnknownFunctionalArea, empty);
            }
            if (!type.LinkTemplate.StartsWith('/'))
            {
                return Result<FeatureRegistry>.Fail(FeatureRegistryErrorCodes.InvalidLinkTemplate, empty);
            }
            if (!codes.Add(type.Code))
            {
                return Result<FeatureRegistry>.Fail(FeatureRegistryErrorCodes.DuplicateActivityType, empty);
            }
        }

        return Result<FeatureRegistry>.Ok(new FeatureRegistry(supportedTypes));
    }

    public IReadOnlyCollection<SupportedActivityType> SupportedActivityTypes => _byCode.Values;

    public IReadOnlyCollection<FunctionalArea> AvailableAreas =>
        _byCode.Values.Select(type => type.Area).Distinct().OrderBy(area => area).ToArray();

    public bool IsActivitySupported(string? activityType)
    {
        var code = SupportedActivityType.Normalize(activityType);
        return code.Length > 0 && _byCode.ContainsKey(code);
    }

    public bool IsAreaAvailable(FunctionalArea area)
    {
        return _byCode.Values.Any(type => type.Area == area);
    }

    public Result<string> BuildLink(string? activityType, Guid offeringId, Guid itemId)
    {
        if (offeringId == Guid.Empty || itemId == Guid.Empty)
        {
            return Result<string>.Fail(FeatureRegistryErrorCodes.IdentifierRequired, "");
        }

        var code = SupportedActivityType.Normalize(activityType);
        if (!_byCode.ContainsKey(code))
        {
            return Result<string>.Fail(FeatureRegistryErrorCodes.UnsupportedActivityType, "");
        }

        return Result<string>.Ok(_byCode[code].BuildLink(offeringId, itemId));
    }
}
