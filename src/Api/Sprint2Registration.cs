using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Api;

public static partial class Sprint2Registration
{
    public static IServiceCollection AddSprint2Features(this IServiceCollection services)
    {
        RegisterGroupEditing(services);
        RegisterMembershipHistory(services); 
        RegisterGroupRoster(services);     
        RegisterStudentMove(services);  
        RegisterAudienceView(services);   
        RegisterContentVisibility(services); 

        return services;
    }

    public static WebApplication MapSprint2DevelopmentEndpoints(this WebApplication app)
    {
        MapAudienceView(app);

        return app;
    }

    static partial void RegisterGroupEditing(IServiceCollection services);
    static partial void RegisterMembershipHistory(IServiceCollection services);
    static partial void RegisterGroupRoster(IServiceCollection services);
    static partial void RegisterStudentMove(IServiceCollection services);
    static partial void RegisterAudienceView(IServiceCollection services);
    static partial void RegisterContentVisibility(IServiceCollection services);

    static partial void MapAudienceView(WebApplication app);
}