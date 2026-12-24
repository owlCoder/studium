using Api.Identity;
using Application.Academic;
using Application.Access;
using Application.Users;
using UserErrors = Domain.Users.UserErrors;

namespace Api.Academic;

/// <summary>
/// ST-004: HTTP ulaz za stanje i arhiviranost izvođenja.
/// Korisnik se uzima iz sesije; stanje vidi samo administrator.
/// Pravila su u Application sloju (GetOfferingStatusesHandler), bez izuzetaka i bez null vrednosti.
/// Primer: GET /offerings/statuses?ids={id1}&amp;ids={id2}
/// </summary>
public static class OfferingStatusEndpoints
{
    public static IEndpointRouteBuilder MapOfferingStatusEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/offerings/statuses", GetStatusesAsync);

        return app;
    }

    private static async Task<IResult> GetStatusesAsync(
        Guid[] ids,
        HttpContext httpContext,
        AdministratorGuard administratorGuard,
        GetOfferingStatusesHandler handler,
        CancellationToken cancellationToken)
    {
        if (!httpContext.User.TryGetSessionUserId(out var userId))
        {
            return Results.Unauthorized();
        }

        var admin = await administratorGuard.AuthorizeAdministratorAsync(userId, cancellationToken);
        if (admin.IsFailure)
        {
            return admin.Error == UserErrors.ActorNotAuthenticated
                ? Results.Unauthorized()
                : Results.Forbid();
        }

        var query = new GetOfferingStatusesQuery(new UserContext(userId, UserRole.Administrator), ids);
        var result = await handler.HandleAsync(query, cancellationToken);

        if (result.IsFailure || result.Value is not IReadOnlyList<OfferingStatus> statuses)
        {
            return Results.BadRequest(new { error = result.Error });
        }

        var response = statuses
            .Select(s => new OfferingStatusResponse(
                s.OfferingId,
                AcademicYearOverviewText.StateName(s.State),
                s.IsArchived))
            .ToList();

        return Results.Ok(response);
    }
}

/// <summary>Odgovor za jedno izvođenje: stanje kao tekst (U pripremi, Aktivno, Završeno) i arhiviranost.</summary>
public sealed record OfferingStatusResponse(Guid OfferingId, string State, bool IsArchived);
