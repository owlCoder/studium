using System.Security.Claims;
using Api.Identity;
using Application.Submissions;
using Application.Users;
using Domain.Users;
using Infrastructure.Demo;

namespace Api.Authentication;

public sealed class HttpCurrentStudent(
    IHttpContextAccessor httpContext,
    IUserRepository users,
    IHostEnvironment environment) : ICurrentUser
{
    public async Task<Guid> GetStudentIdAsync()
    {
        var context = httpContext.HttpContext;
        var identity = context?.User.Identity as ClaimsIdentity;
        if (identity?.IsAuthenticated != true ||
            !Guid.TryParse(identity.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ||
            id == Guid.Empty)
        {
            return Guid.Empty;
        }

        if (identity.AuthenticationType == DemoAuthHandler.SchemeName &&
            (id == SubmissionDemoData.StudentId || id == DemoData.DemoStudentId))
        {
            return id;
        }

        var user = await users.GetByIdAsync(id, context!.RequestAborted);
        if (user is not null)
            return user.Role == UserRole.Student ? id : Guid.Empty;

        return environment.IsDevelopment() &&
            identity.AuthenticationType == SessionAuthenticationHandler.SchemeName &&
            id == DemoData.DemoStudentId
                ? id
                : Guid.Empty;
    }
}
