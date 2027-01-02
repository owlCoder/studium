using System.Security.Claims;
using Application.Users;
using Domain.Users;
using Api.Home;
using Api.Courses.Access;

namespace Api.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/users", async (
            RegisterUserRequest request,
            HttpContext httpContext,
            CreateUserHandler handler,
            CancellationToken cancellationToken) =>
        {
            // Nalog sa ulogom višom od studenta pravi samo aktivan administrator.
            // Izostavljena uloga je 0 (Administrator), pa i ona traži administratora.
            if (request.Role != UserRole.Student)
            {
                var denied = await EndpointAccess.DenyUnlessAsync(httpContext, [UserRole.Administrator]);
                if (denied is not null)
                {
                    return denied;
                }
            }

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
                    created.IsEmailConfirmed,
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

        app.MapPost("/users/{userId:guid}/email", async (
            Guid userId,
            SetUserEmailRequest request,
            HttpContext httpContext,
            SetUserEmailHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (IsDifferentAuthenticatedUser(httpContext, userId))
            {
                return Results.Json(
                    new { error = "Korisnik može unijeti isključivo sopstvenu adresu elektronske pošte." },
                    statusCode: StatusCodes.Status403Forbidden);
            }

            try
            {
                var updated = await handler.HandleAsync(new SetUserEmailCommand(userId, request.Email), cancellationToken);
                return Results.Ok(new
                {
                    updated.Id,
                    updated.Email,
                    updated.IsEmailConfirmed
                });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
        });

        app.MapPost("/users/{userId:guid}/email/confirm", async (
            Guid userId,
            HttpContext httpContext,
            ConfirmUserEmailHandler handler,
            CancellationToken cancellationToken) =>
        {
            if (IsDifferentAuthenticatedUser(httpContext, userId))
            {
                return Results.Json(
                    new { error = "Korisnik može potvrditi isključivo sopstvenu adresu elektronske pošte." },
                    statusCode: StatusCodes.Status403Forbidden);
            }

            try
            {
                var confirmed = await handler.HandleAsync(new ConfirmUserEmailCommand(userId), cancellationToken);
                return Results.Ok(new
                {
                    confirmed.Id,
                    confirmed.Email,
                    confirmed.IsEmailConfirmed
                });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return Results.NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.Conflict(new { error = ex.Message });
            }
        });

        app.MapPut("/users/{userId:guid}/deactivate", async (
            Guid userId,
            HttpContext httpContext,
            DeactivateUserHandler handler,
            CancellationToken cancellationToken) =>
        {
            var claimValue = httpContext.User
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(claimValue, out var actorId) || actorId == Guid.Empty)
            {
                return Results.Unauthorized();
            }

            var result = await handler.HandleAsync(
                actorId,
                userId,
                cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : MapDeactivationError(result.Error);
        })
        .RequireAuthorization(HomeEndpoints.SessionOnlyPolicy);
        return app;
    }

    private static IResult MapDeactivationError(string error)
    {
        var (code, statusCode) = error switch
        {
            UserErrors.InvalidTargetUserId =>
                ("InvalidTargetUserId", StatusCodes.Status400BadRequest),

            UserErrors.ActorNotAuthenticated =>
                ("ActorNotAuthenticated", StatusCodes.Status401Unauthorized),

            UserErrors.ActorNotAuthorized =>
                ("ActorNotAuthorized", StatusCodes.Status403Forbidden),

            UserErrors.UserNotFound =>
                ("UserNotFound", StatusCodes.Status404NotFound),

            UserErrors.UserAlreadyInactive =>
                ("UserAlreadyInactive", StatusCodes.Status409Conflict),

            UserErrors.LastActiveAdministrator =>
                ("LastActiveAdministrator", StatusCodes.Status409Conflict),

            UserErrors.RequestCancelled =>
                ("RequestCancelled", 499),

            _ =>
                ("UnexpectedError", StatusCodes.Status500InternalServerError)
        };

        var message = statusCode == StatusCodes.Status500InternalServerError
            ? "Došlo je do interne greške."
            : error;

        return Results.Json(
            new
            {
                code,
                message
            },
            statusCode: statusCode);
    }

    private static bool IsDifferentAuthenticatedUser(HttpContext context, Guid targetUserId)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var claimValue = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(claimValue, out var actorId) && actorId != Guid.Empty)
            {
                return actorId != targetUserId;
            }
        }

        return false;
    }
}

public sealed record RegisterUserRequest(
    string FirstName,
    string LastName,
    string Username,
    UserRole Role,
    string? Email = null);

public sealed record SetUserEmailRequest(string Email);
