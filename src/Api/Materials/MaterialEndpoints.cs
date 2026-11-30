using System.Security.Claims;
using Application.Materials;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Materials;

/// <summary>
/// HTTP endpointi ST-009 (nastavni materijali). Poslovna pravila su u slučajevima upotrebe
/// (<c>Application.Materials</c>); endpointi samo čitaju identitet, pozivaju slučaj upotrebe
/// i prevode ishod u HTTP status.
/// Zajednički redosled: 401 bez identiteta → 404 ako materijal ne postoji → 403 ako korisnik
/// nije nastavno osoblje izvođenja (ST-005) → 400 za neispravne podatke → uspeh.
/// Identitet se čita iz <see cref="ClaimsPrincipal"/> (<c>NameIdentifier</c>).
/// </summary>
public static class MaterialEndpoints
{
    public static IEndpointRouteBuilder MapMaterialEndpoints(this IEndpointRouteBuilder app)
    {
        // US-01: kreiranje materijala kao nacrta na konkretnom izvođenju.
        app.MapPost("/offerings/{offeringId:guid}/materials", CreateMaterialAsync);

        // US-04/05/06: otpremanje jedne ili više datoteka (multipart/form-data).
        // Antiforgery je isključen jer način prijave (ST-002) još nije izabran;
        // uz prijavu kolačićem zaštitu treba uključiti.
        app.MapPost("/materials/{materialId:guid}/attachments", UploadAttachmentsAsync)
            .DisableAntiforgery();

        // US-07: uklanjanje jednog priloga (zapis, pa datoteka iz skladišta).
        app.MapDelete("/materials/{materialId:guid}/attachments/{attachmentId:guid}", RemoveAttachmentAsync);

        return app;
    }

    private static async Task<IResult> CreateMaterialAsync(
        Guid offeringId,
        CreateMaterialRequest request,
        HttpContext httpContext,
        CreateMaterialHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        return await ExecuteAsync(validationKey: null, async () =>
        {
            var id = await handler.HandleAsync(
                new CreateMaterialCommand(userId, offeringId, request.Name ?? string.Empty, request.Description),
                cancellationToken);

            return Results.Created(
                $"/offerings/{offeringId}/materials/{id}",
                new CreateMaterialResponse(id, "Draft"));
        });
    }

    // 201 ako su sve datoteke sačuvane, 200 ako bar jedna nije; telo uvek sadrži
    // rezultat po datoteci (US-06). Neispravna ili odbijena datoteka (US-05) → 400, ništa se ne čuva.
    private static async Task<IResult> UploadAttachmentsAsync(
        Guid materialId,
        IFormFileCollection files,
        HttpContext httpContext,
        UploadMaterialAttachmentsHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var uploaded = files
            .Select(f => new UploadedFile(f.FileName, f.ContentType, f.Length, f.OpenReadStream))
            .ToArray();

        return await ExecuteAsync(validationKey: "files", async () =>
        {
            var results = await handler.HandleAsync(
                new UploadMaterialAttachmentsCommand(userId, materialId, uploaded),
                cancellationToken);

            if (results is null)
                return Results.NotFound();

            return results.All(r => r.Saved)
                ? Results.Created((string?)null, results)
                : Results.Ok(results);
        });
    }

    // 204 kada je prilog uklonjen; 404 ako materijal ili prilog ne postoji ili prilog pripada drugom materijalu.
    // 403 ako korisnik nije nastavno osoblje izvođenja materijala.
    private static async Task<IResult> RemoveAttachmentAsync(
        Guid materialId,
        Guid attachmentId,
        HttpContext httpContext,
        RemoveMaterialAttachmentHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new RemoveMaterialAttachmentCommand(userId, materialId, attachmentId), cancellationToken);

        return result.IsSuccess
            ? Results.NoContent()
            : ToHttp(result.Error, validationKey: "request");
    }

    /// <summary>
    /// Identitet prijavljenog korisnika. Dok ST-002 ne doda pravu prijavu, identitet daje
    /// demo prijava tima ST-006 (samo Development/KT1); bez nje svaki zahtev dobija 401.
    /// </summary>
    private static bool TryGetUserId(HttpContext httpContext, out Guid userId)
    {
        var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out userId) && userId != Guid.Empty;
    }

    /// <summary>
    /// Prevodi grešku slučaja upotrebe ST-009 (<see cref="MaterialError"/>) u HTTP odgovor
    /// prema kodu greške: <c>materijal.nije_pronadjen</c> i <c>prilog.nije_pronadjen</c> → 404,
    /// <c>materijal.pristup_odbijen</c> → 403 sa porukom, svaki drugi kod → 400 sa porukom
    /// pod ključem <paramref name="validationKey"/>.
    /// </summary>

    private static IResult ToHttp(MaterialError error, string validationKey) =>
        error.Code switch
        {
            "materijal.nije_pronadjen" or "prilog.nije_pronadjen" => Results.NotFound(),
            "materijal.pristup_odbijen" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status403Forbidden),
            _ => ValidationProblem(validationKey, error.Message),
        };

    /// <summary>
    /// Prevodi izuzetke slučajeva upotrebe ST-009 u HTTP odgovore:
    /// <see cref="MaterialAccessDeniedException"/> → 403,
    /// <see cref="AttachmentRejectedException"/> i <see cref="ArgumentException"/> → 400.
    /// <paramref name="validationKey"/> je ključ greške u odgovoru; <c>null</c> znači naziv
    /// parametra iz izuzetka (npr. <c>name</c>).
    /// TODO(ST-009 Result): privremeni most M4. Koristi se samo za endpointe čiji slučajevi
    /// upotrebe još prijavljuju greške izuzecima (Create, Upload); ukloniti kad svi pređu na
    /// <see cref="MaterialResult{TValue}"/> i <see cref="ToHttp"/>.
    /// </summary>
    private static async Task<IResult> ExecuteAsync(string? validationKey, Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (MaterialAccessDeniedException ex)
        {
            // Results.Forbid() zahteva šemu prijave koja podržava zabranu; ovde se vraća 403 sa porukom.
            return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
        }
        catch (AttachmentRejectedException ex)
        {
            return ValidationProblem(validationKey ?? "files", ex.Message);
        }
        catch (ArgumentException ex)
        {
            var message = ex.ParamName is null
                ? ex.Message
                : ex.Message.Replace($" (Parameter '{ex.ParamName}')", string.Empty);

            return ValidationProblem(validationKey ?? ex.ParamName ?? "request", message);
        }
    }

    private static IResult ValidationProblem(string key, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [key] = [message] });
}

internal sealed record CreateMaterialRequest(string? Name, string? Description);

internal sealed record CreateMaterialResponse(Guid Id, string PublicationState);
