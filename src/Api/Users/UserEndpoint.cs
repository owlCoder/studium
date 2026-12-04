using Application.Users;
using Domain.Users;

namespace Api.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/users", async (
            RegisterUserRequest request,
            CreateUserHandler handler,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var command = new CreateUserCommand(
                    request.FirstName,
                    request.LastName,
                    request.Username,
                    request.Role,
                    request.Email);

                var created = await handler.HandleAsync(command, cancellationToken);

                return Results.Created($"/users/{created.Id}", new
                {
                    created.Id,
                    created.FirstName,
                    created.LastName,
                    created.Username,
                    created.Email,
                    Role = created.Role.ToString()
                });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
        });

        return app;
    }
}

public sealed record RegisterUserRequest(
    string FirstName,
    string LastName,
    string Username,
    UserRole Role,
    string? Email = null);
