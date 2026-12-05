using Application.Groups;
using Microsoft.Extensions.DependencyInjection;

namespace Api;


public static partial class Sprint2Registration
{
    static partial void RegisterStudentMove(IServiceCollection services)
    {
        services.AddScoped<MoveStudentToGroupHandler>();
    }
}
