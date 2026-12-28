using System.Security.Claims;
using Application.Materials;
using Domain.Materials;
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

        // US-10: lista objavljenih materijala izvođenja za upisanog studenta (ST-006).
        app.MapGet("/offerings/{offeringId:guid}/materials", ListPublishedMaterialsForStudentAsync);

        // US-04/05/06: otpremanje jedne ili više datoteka (multipart/form-data).
        // Antiforgery je isključen jer način prijave (ST-002) još nije izabran;
        // uz prijavu kolačićem zaštitu treba uključiti.
        app.MapPost("/materials/{materialId:guid}/attachments", UploadAttachmentsAsync)
            .DisableAntiforgery();

        // US-07: uklanjanje jednog priloga (zapis, pa datoteka iz skladišta).
        app.MapDelete("/materials/{materialId:guid}/attachments/{attachmentId:guid}", RemoveAttachmentAsync);

        // US-07: uklanjanje jedne spoljne veze.
        app.MapDelete("/materials/{materialId:guid}/links/{linkId:guid}", RemoveExternalLinkAsync);

        // Zaštita pristupa, tačka 1: preuzimanje jednog priloga uz proveru članstva pri svakom zahtevu.
        app.MapGet("/materials/{materialId:guid}/attachments/{attachmentId:guid}", DownloadAttachmentAsync);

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

        // Create je bio poslednji endpoint koji je koristio ExecuteAsync (most M4, hvatanje izuzetaka).
        // Sada ide kao i ostali: proveri se IsFailure, a ToHttp prevede kod greške u status
        // (pristup_odbijen → 403, validacija → 400 pod ključem "name", kao i ranije;
        // ST-010, US-05: fascikla koje nema na tom izvođenju → 404).
        // Klijent i dalje može da pošalje null za tekstualno polje, pa se ovde pretvara u prazan tekst.
        var result = await handler.HandleAsync(
            new CreateMaterialCommand(
                userId,
                offeringId,
                request.Name ?? string.Empty,
                request.Description ?? string.Empty,
                request.FolderId),
            cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "name");

        return Results.Created(
            $"/offerings/{offeringId}/materials/{result.Value}",
            new CreateMaterialResponse(result.Value, "Draft"));
    }

    // US-10: 401 bez identiteta → 403 ako korisnik nije aktivan student izvođenja (ST-006)
    // → 200 sa listom objavljenih materijala (naziv i opis); prazna lista ako ih nema.
    // Nacrti i povučeni materijali se ne vraćaju.
    private static async Task<IResult> ListPublishedMaterialsForStudentAsync(
        Guid offeringId,
        HttpContext httpContext,
        ListPublishedMaterialsForStudentHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new ListPublishedMaterialsForStudentQuery(userId, offeringId),
            cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "request");

        return Results.Ok(result.Value);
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

        var result = await handler.HandleAsync(
            new UploadMaterialAttachmentsCommand(userId, materialId, uploaded), cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "files");

        return result.Value.All(r => r.Saved)
            ? Results.Created((string?)null, result.Value)
            : Results.Ok(result.Value);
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

    // 204 kada je veza uklonjena; 404 ako materijal ili veza ne postoji ili veza pripada drugom materijalu.
    // 403 ako korisnik nije nastavno osoblje izvođenja materijala.
    private static async Task<IResult> RemoveExternalLinkAsync(
        Guid materialId,
        Guid linkId,
        HttpContext httpContext,
        RemoveMaterialExternalLinkHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new RemoveMaterialExternalLinkCommand(userId, materialId, linkId), cancellationToken);

        return result.IsSuccess
            ? Results.NoContent()
            : ToHttp(result.Error, validationKey: "request");
    }

    // Prilog nasleđuje pravo materijala: preuzima ga samo nastavno osoblje (ST-005) ili aktivan
    // student (ST-006) izvođenja materijala. 403 bez prava; 404 ako materijal ili prilog ne postoji,
    // prilog pripada drugom materijalu ili mu nedostaje sadržaj; 200 sa datotekom.
    private static async Task<IResult> DownloadAttachmentAsync(
        Guid materialId,
        Guid attachmentId,
        HttpContext httpContext,
        DownloadMaterialAttachmentHandler handler,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new DownloadMaterialAttachmentCommand(userId, materialId, attachmentId),
            cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "request");

        // Results.File zatvara tok po slanju odgovora.
        return Results.File(
            result.Value.Content,
            result.Value.Attachment.ContentType,
            result.Value.Attachment.OriginalFileName);
    }

    /// <summary>
    /// Identitet prijavljenog korisnika. Dok ST-002 ne doda pravu prijavu, identitet daje
    /// demo prijava tima ST-006 (samo Development/KT1); bez nje svaki zahtev dobija 401.
    /// Koriste ga i endpointi fascikli (ST-010, <see cref="MaterialFolderEndpoints"/>).
    /// </summary>
    internal static bool TryGetUserId(HttpContext httpContext, out Guid userId)
    {
        var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out userId) && userId != Guid.Empty;
    }

    /// <summary>
    /// Prevodi grešku slučaja upotrebe ST-009 (<see cref="MaterialError"/>) u HTTP odgovor
    /// prema kodu greške: <c>materijal.nije_pronadjen</c>, <c>prilog.nije_pronadjen</c>,
    /// <c>prilog.sadrzaj_nedostaje</c>, <c>veza.nije_pronadjena</c> i <c>fascikla.nije_pronadjena</c> → 404,
    /// <c>materijal.pristup_odbijen</c> → 403 sa porukom, <c>materijal.zastarela_verzija</c> → 409 sa
    /// porukom, <c>prilog.citanje_neuspesno</c> → 500
    /// (greška skladišta, a ne zahteva), svaki drugi kod → 400 sa porukom
    /// pod ključem <paramref name="validationKey"/>.
    /// </summary>

    private static IResult ToHttp(MaterialError error, string validationKey) =>
        error.Code switch
        {
            "materijal.nije_pronadjen" or "prilog.nije_pronadjen" or "prilog.sadrzaj_nedostaje" or "veza.nije_pronadjena" or "fascikla.nije_pronadjena" => Results.NotFound(),
            "materijal.pristup_odbijen" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status403Forbidden),
            "materijal.zastarela_verzija" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status409Conflict),
            "prilog.citanje_neuspesno" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status500InternalServerError),
            _ => ValidationProblem(validationKey, error.Message),
        };

    private static IResult ValidationProblem(string key, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [key] = [message] });
}

internal sealed class CreateMaterialRequest
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;

    /// <summary>Bez fascikle materijal ide u koren izvođenja (ST-010, US-05).</summary>
    public Guid FolderId { get; init; } = MaterialFolder.RootId;
}

internal sealed class CreateMaterialResponse
{
    public CreateMaterialResponse(Guid id, string publicationState)
    {
        Id = id;
        PublicationState = publicationState;
    }

    public Guid Id { get; }
    public string PublicationState { get; }
}
