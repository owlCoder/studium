using Application.Contributions;
using Infrastructure.Contributions;

namespace Api;

/// <summary>Registracije ST-026 (doprinosi), da <c>Program.cs</c> ostane kratak i bez konflikata sa drugim timovima.</summary>
public static class ContributionServiceCollectionExtensions
{
    public static IServiceCollection AddContributions(this IServiceCollection services)
    {
        // Privremeno memorijsko skladište sa demo podacima (do odluke o trajnom skladištu).
        services.AddSingleton(_ => DemoContributions.Create());
        services.AddSingleton<IContributionReader>(sp => sp.GetRequiredService<InMemoryContributionReader>());
        services.AddSingleton<IContributionRepository>(sp => sp.GetRequiredService<InMemoryContributionReader>());

        // Privremena veza zaduženje → izvođenje (do integracije ST-025).
        services.AddSingleton(_ => DemoContributions.CreateOfferingReader());
        services.AddSingleton<IContributionOfferingReader>(sp => sp.GetRequiredService<InMemoryContributionOfferingReader>());

        services.AddSingleton<IContributionReadService, ContributionReadService>();
        services.AddSingleton<ContributionReviewHandler>();

        // IStaffOfferingsReader (angažovanja, ST-007) registruje Program.cs.
        services.AddScoped<ViewerResolver>();
        return services;
    }
}
