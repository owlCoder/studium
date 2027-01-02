using Application.Groups;
using Microsoft.Extensions.DependencyInjection;

namespace Api;

public static partial class Sprint2Registration
{
    static partial void RegisterMembershipHistory(IServiceCollection services)
    {
        services.AddScoped<GetStudentMembershipHistoryHandler>();
    }
}