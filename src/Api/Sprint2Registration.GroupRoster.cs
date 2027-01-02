using Application.Groups;
using Microsoft.Extensions.DependencyInjection;

namespace Api;

// Priča KG: registracija u zajednickom Sprint2Registration (partial metoda).
public static partial class Sprint2Registration
{
    static partial void RegisterGroupRoster(IServiceCollection services)
    {
        services.AddScoped<GetGroupRosterHandler>();
    }
}
