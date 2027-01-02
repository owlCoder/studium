using Application.Groups;
using Microsoft.Extensions.DependencyInjection;

namespace Api;

public static partial class Sprint2Registration
{
    static partial void RegisterGroupEditing(IServiceCollection services)
    {
        services.AddScoped<UpdateGroupHandler>();
        services.AddScoped<DeleteGroupHandler>();
    }
}