using Application.Materials;

namespace Api.Materials;

/// <summary>
/// HTTP endpointi ST-010 (organizacija nastavnih materijala). Poslovna pravila su u slučajevima
/// upotrebe (<c>Application.Materials</c>); endpointi samo čitaju identitet, pozivaju slučaj
/// upotrebe i prevode ishod u HTTP status.
/// </summary>
public static class MaterialFolderEndpoints
{
    public static IEndpointRouteBuilder MapMaterialFolderEndpoints(this IEndpointRouteBuilder app)
    {
        // US-01: kreiranje fascikle u korenu izvođenja.
        app.MapPost("/offerings/{offeringId:guid}/material-folders", CreateFolderAsync);

        return app;
    }

    // 401 bez identiteta → 403 ako korisnik nije nastavno osoblje izvođenja (ST-005)
    // → 400 za prazan naziv → 409 ako je naziv ili mesto u redosledu zauzeto → 201.
    private static async Task<IResult> CreateFolderAsync(
        Guid offeringId,
        CreateMaterialFolderRequest request,
        HttpContext httpContext,
        CreateMaterialFolderHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new CreateMaterialFolderCommand(userId, offeringId, request.Name ?? string.Empty),
            cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "name");

        var folder = result.Value;
        return Results.Created(
            $"/offerings/{offeringId}/material-folders/{folder.Id}",
            new CreateMaterialFolderResponse(folder.Id, folder.Name, folder.SortOrder));
    }

    /// <summary>
    /// Prevodi grešku slučaja upotrebe ST-010 u HTTP odgovor prema kodu:
    /// <c>fascikla.pristup_odbijen</c> → 403, <c>fascikla.naziv_zauzet</c> i
    /// <c>fascikla.redosled_zauzet</c> → 409 (zahtev je ispravan, ali se sukobljava sa postojećim
    /// stanjem), svaki drugi kod → 400 sa porukom pod ključem <paramref name="validationKey"/>.
    /// </summary>
    private static IResult ToHttp(MaterialError error, string validationKey) =>
        error.Code switch
        {
            "fascikla.pristup_odbijen" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status403Forbidden),
            "fascikla.naziv_zauzet" or "fascikla.redosled_zauzet" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status409Conflict),
            _ => Results.ValidationProblem(new Dictionary<string, string[]> { [validationKey] = [error.Message] }),
        };
}

internal sealed record CreateMaterialFolderRequest(string? Name);

internal sealed record CreateMaterialFolderResponse(Guid Id, string Name, int SortOrder);
