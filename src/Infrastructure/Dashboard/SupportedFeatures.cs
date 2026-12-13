using Domain.Common;
using Domain.Dashboard;

namespace Infrastructure.Dashboard;

public static class SupportedFeatures
{
    public const string Announcement = "announcement";
    public const string Material = "material";
    public const string Assignment = "assignment";

    public static IReadOnlyList<SupportedActivityType> ActivityTypes { get; } = new[]
    {
        new SupportedActivityType(Announcement, FunctionalArea.Announcements,
            "/offerings/{offeringId}/announcements/{itemId}"),
        new SupportedActivityType(Material, FunctionalArea.Materials,
            "/offerings/{offeringId}/materials/{itemId}"),
        new SupportedActivityType(Assignment, FunctionalArea.Assignments,
            "/offerings/{offeringId}/assignments/{itemId}")
    };

    /// <summary>Neispravna lista vrsta vraća neuspeh sa kodom, pa se ne dobija tiho prazan registar.</summary>
    public static Result<FeatureRegistry> CreateRegistry() => FeatureRegistry.Create(ActivityTypes);
}
