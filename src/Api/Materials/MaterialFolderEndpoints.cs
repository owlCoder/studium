using System.Text.Json.Serialization;
using Application.Materials;
using Domain.Materials;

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
        // US-01 i US-02: kreiranje fascikle u korenu izvođenja ili u nadređenoj fascikli.
        app.MapPost("/offerings/{offeringId:guid}/material-folders", CreateFolderAsync);

        // US-04: struktura fascikli i materijala izvođenja za nastavno osoblje.
        app.MapGet("/offerings/{offeringId:guid}/material-folders", GetStructureAsync);

        // Struktura za studenta: iste fascikle, samo objavljeni materijali.
        app.MapGet("/offerings/{offeringId:guid}/material-structure", GetStructureForStudentAsync);

        // Preimenovanje foldera. Fascikla se traži po identifikatoru, a izvođenje se
        // čita iz nje, pa adresa ne nosi izvođenje.
        app.MapPut("/material-folders/{folderId:guid}/name", RenameFolderAsync);

        // US-09: pomeranje fascikle za jedno mesto na njenom nivou. Smer je u adresi, pa nema tela zahteva.
        app.MapPost("/material-folders/{folderId:guid}/move-up", MoveFolderUpAsync);
        app.MapPost("/material-folders/{folderId:guid}/move-down", MoveFolderDownAsync);

        // US-08: premeštanje fascikle, sa svim sadržajem, u drugu fasciklu ili u koren izvođenja
        // (MaterialFolder.RootId). Izostavljen parentFolderId i null se odbijaju.
        app.MapPut("/material-folders/{folderId:guid}/parent", MoveFolderAsync);

        // US-10: uklanjanje prazne fascikle. Izvođenje se čita iz fascikle, pa ga adresa ne nosi.
        app.MapDelete("/material-folders/{folderId:guid}", RemoveFolderAsync);

        // US-06: premeštanje materijala u drugu fasciklu ili u koren izvođenja (MaterialFolder.RootId).
        // Izostavljen folderId i null se odbijaju. Izvođenje se čita iz materijala, pa adresa ne nosi izvođenje.
        app.MapPut("/materials/{materialId:guid}/folder", MoveMaterialAsync);

        // US-09: pomeranje materijala za jedno mesto u njegovoj fascikli, isto kao za fascikle.
        app.MapPost("/materials/{materialId:guid}/move-up", MoveMaterialUpAsync);
        app.MapPost("/materials/{materialId:guid}/move-down", MoveMaterialDownAsync);

        return app;
    }

    // 401 bez identiteta → 403 ako korisnik nije nastavno osoblje izvođenja (ST-005)
    // → 400 za prazan naziv → 404 ako nadređena fascikla ne postoji na tom izvođenju
    // → 409 ako je naziv ili mesto u redosledu zauzeto → 201.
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
            new CreateMaterialFolderCommand(
                userId,
                offeringId,
                request.Name ?? string.Empty,
                request.ParentFolderId),
            cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "name");

        var folder = result.Value;
        return Results.Created(
            $"/offerings/{offeringId}/material-folders/{folder.Id}",
            new CreateMaterialFolderResponse(folder.Id, folder.Name, folder.SortOrder));
    }

    // 401 bez identiteta → 403 ako korisnik nije nastavno osoblje izvođenja (ST-005)
    // → 500 ako su sačuvani podaci o fasciklama neispravni → 200 sa stablom.
    // Prazna struktura je 200 sa praznim listama, pa se razlikuje od greške.
    private static async Task<IResult> GetStructureAsync(
        Guid offeringId,
        HttpContext httpContext,
        GetMaterialStructureForStaffHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new GetMaterialStructureForStaffQuery(userId, offeringId),
            cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "request");

        var root = result.Value;
        return Results.Ok(new MaterialStructureResponse(
            root.Folders.Select(MaterialFolderResponse.From).ToArray(),
            root.Materials.Select(StructureMaterialResponse.From).ToArray()));
    }

    // 401 bez identiteta → 403 ako korisnik nije aktivan student izvođenja (ST-006)
    // → 500 ako su sačuvani podaci o fasciklama neispravni → 200 sa stablom.
    private static async Task<IResult> GetStructureForStudentAsync(
        Guid offeringId,
        HttpContext httpContext,
        GetMaterialStructureForStudentHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new GetMaterialStructureForStudentQuery(userId, offeringId),
            cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "request");

        var root = result.Value;
        return Results.Ok(new StudentMaterialStructureResponse(
            root.Folders.Select(StudentMaterialFolderResponse.From).ToArray(),
            root.Materials.Select(StudentStructureMaterialResponse.From).ToArray()));
    }

    // 401 bez identiteta → 404 ako fascikla ne postoji → 403 ako korisnik nije nastavno osoblje
    // izvođenja fascikle (ST-005) → 400 za prazan naziv → 409 ako je naziv zauzet na tom nivou
    // → 200 sa fasciklom. Menja se samo naziv, pa identifikator i mesto ostaju isti.
    private static async Task<IResult> RenameFolderAsync(
        Guid folderId,
        RenameMaterialFolderRequest request,
        HttpContext httpContext,
        RenameMaterialFolderHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new RenameMaterialFolderCommand(userId, folderId, request.Name ?? string.Empty),
            cancellationToken);

        if (result.IsFailure)
            return ToHttp(result.Error, validationKey: "name");

        var folder = result.Value;
        return Results.Ok(new RenameMaterialFolderResponse(folder.Id, folder.Name, folder.SortOrder));
    }

    private static Task<IResult> MoveFolderUpAsync(
        Guid folderId,
        HttpContext httpContext,
        ReorderMaterialFolderHandler handler,
        CancellationToken cancellationToken) =>
        ReorderFolderAsync(folderId, ReorderDirection.Up, httpContext, handler, cancellationToken);

    private static Task<IResult> MoveFolderDownAsync(
        Guid folderId,
        HttpContext httpContext,
        ReorderMaterialFolderHandler handler,
        CancellationToken cancellationToken) =>
        ReorderFolderAsync(folderId, ReorderDirection.Down, httpContext, handler, cancellationToken);

    // 401 bez identiteta → 404 ako fascikla ne postoji → 403 ako korisnik nije nastavno osoblje
    // izvođenja fascikle (ST-005) → 409 ako je fascikla već prva ili poslednja na nivou → 204.
    private static async Task<IResult> ReorderFolderAsync(
        Guid folderId,
        ReorderDirection direction,
        HttpContext httpContext,
        ReorderMaterialFolderHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new ReorderMaterialFolderCommand(userId, folderId, direction),
            cancellationToken);

        return result.IsFailure
            ? ToHttp(result.Error, validationKey: "folderId")
            : Results.NoContent();
    }

    // 401 bez identiteta → 400 ako parentFolderId nije poslat → 404 ako fascikla ne postoji
    // → 403 ako korisnik nije nastavno osoblje izvođenja fascikle (ST-005) → 404 ako odredište
    // ne postoji ili pripada drugom izvođenju (isti odgovor, da se ne otkrije tuđa fascikla)
    // → 409 ako je odredište sama fascikla ili njena podfascikla, ili je naziv tamo zauzet → 204.
    private static async Task<IResult> MoveFolderAsync(
        Guid folderId,
        MoveMaterialFolderRequest request,
        HttpContext httpContext,
        MoveMaterialFolderHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        // Koren se bira samo izričitim RootId, da pogrešno ime polja ne bi premestilo fasciklu u koren.
        if (!request.IsParentFolderIdProvided)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["parentFolderId"] = [$"Odredišna fascikla nije zadata. Za koren izvođenja pošalji {MaterialFolder.RootId}."]
            });

        var result = await handler.HandleAsync(
            new MoveMaterialFolderCommand(userId, folderId, request.ParentFolderId),
            cancellationToken);

        return result.IsFailure
            ? ToHttp(result.Error, validationKey: "parentFolderId")
            : Results.NoContent();
    }

    // 401 bez identiteta → 404 ako fascikla ne postoji → 403 ako korisnik nije nastavno osoblje
    // izvođenja fascikle (ST-005) → 409 ako fascikla ima podfascikle ili materijale → 204.
    private static async Task<IResult> RemoveFolderAsync(
        Guid folderId,
        HttpContext httpContext,
        RemoveMaterialFolderHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new RemoveMaterialFolderCommand(userId, folderId),
            cancellationToken);

        return result.IsFailure
            ? ToHttp(result.Error, validationKey: "folderId")
            : Results.NoContent();
    }

    // 401 bez identiteta → 400 ako folderId nije poslat → 404 ako materijal ne postoji → 403 ako korisnik nije nastavno osoblje
    // izvođenja materijala (ST-005) → 404 ako odredišna fascikla ne postoji ili pripada drugom
    // izvođenju (isti odgovor, da se ne otkrije tuđa fascikla) → 409 ako je drugi zahtev u
    // međuvremenu izmenio materijal → 204.
    // Menjaju se samo fascikla materijala i mesto u njoj, pa identifikator, prilozi i veze ostaju isti.
    private static async Task<IResult> MoveMaterialAsync(
        Guid materialId,
        MoveMaterialToFolderRequest request,
        HttpContext httpContext,
        MoveMaterialToFolderHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        // Koren se bira samo izričitim RootId, da pogrešno ime polja ne bi premestilo materijal u koren.
        if (!request.IsFolderIdProvided)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["folderId"] = [$"Odredišna fascikla nije zadata. Za koren izvođenja pošalji {MaterialFolder.RootId}."]
            });

        var result = await handler.HandleAsync(
            new MoveMaterialToFolderCommand(userId, materialId, request.FolderId),
            cancellationToken);

        return result.IsFailure
            ? ToHttp(result.Error, validationKey: "folderId")
            : Results.NoContent();
    }

    private static Task<IResult> MoveMaterialUpAsync(
        Guid materialId,
        HttpContext httpContext,
        ReorderMaterialHandler handler,
        CancellationToken cancellationToken) =>
        ReorderMaterialAsync(materialId, ReorderDirection.Up, httpContext, handler, cancellationToken);

    private static Task<IResult> MoveMaterialDownAsync(
        Guid materialId,
        HttpContext httpContext,
        ReorderMaterialHandler handler,
        CancellationToken cancellationToken) =>
        ReorderMaterialAsync(materialId, ReorderDirection.Down, httpContext, handler, cancellationToken);

    // 401 bez identiteta → 404 ako materijal ne postoji → 403 ako korisnik nije nastavno osoblje
    // izvođenja materijala (ST-005) → 409 ako je materijal već prvi ili poslednji na nivou → 204.
    private static async Task<IResult> ReorderMaterialAsync(
        Guid materialId,
        ReorderDirection direction,
        HttpContext httpContext,
        ReorderMaterialHandler handler,
        CancellationToken cancellationToken)
    {
        if (!MaterialEndpoints.TryGetUserId(httpContext, out var userId))
            return Results.Unauthorized();

        var result = await handler.HandleAsync(
            new ReorderMaterialCommand(userId, materialId, direction),
            cancellationToken);

        return result.IsFailure
            ? ToHttp(result.Error, validationKey: "materialId")
            : Results.NoContent();
    }

    /// <summary>
    /// Prevodi grešku slučaja upotrebe ST-010 u HTTP odgovor prema kodu:
    /// <c>fascikla.nije_pronadjena</c> i <c>materijal.nije_pronadjen</c> → 404,
    /// <c>fascikla.pristup_odbijen</c> i <c>materijal.pristup_odbijen</c> → 403, <c>fascikla.naziv_zauzet</c>,
    /// <c>fascikla.redosled_zauzet</c>, <c>fascikla.nije_prazna</c>, <c>fascikla.na_granici_nivoa</c>, <c>fascikla.ciklus</c>,
    /// <c>materijal.na_granici_nivoa</c> i <c>materijal.zastarela_verzija</c> → 409 (zahtev je ispravan, ali
    /// se sukobljava sa postojećim stanjem), <c>struktura.neispravna</c> → 500 (neispravni su sačuvani podaci, a ne zahtev),
    /// svaki drugi kod → 400 sa porukom pod ključem <paramref name="validationKey"/>.
    /// </summary>
    private static IResult ToHttp(MaterialError error, string validationKey) =>
        error.Code switch
        {
            "fascikla.nije_pronadjena" or "materijal.nije_pronadjen" => Results.NotFound(),
            "fascikla.pristup_odbijen" or "materijal.pristup_odbijen" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status403Forbidden),
            "fascikla.naziv_zauzet" or "fascikla.redosled_zauzet" or "fascikla.nije_prazna" or "fascikla.na_granici_nivoa" or "fascikla.ciklus" or "materijal.na_granici_nivoa" or "materijal.zastarela_verzija" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status409Conflict),
            "struktura.neispravna" => Results.Problem(detail: error.Message, statusCode: StatusCodes.Status500InternalServerError),
            _ => Results.ValidationProblem(new Dictionary<string, string[]> { [validationKey] = [error.Message] }),
        };
}

/// <summary>Bez <c>ParentFolderId</c> fascikla se pravi u korenu izvođenja (ST-010, US-02).</summary>
internal sealed class CreateMaterialFolderRequest
{
    public string Name { get; init; } = string.Empty;
    public Guid ParentFolderId { get; init; } = MaterialFolder.RootId;
}

internal sealed class CreateMaterialFolderResponse
{
    public CreateMaterialFolderResponse(Guid id, string name, int sortOrder)
    {
        Id = id;
        Name = name;
        SortOrder = sortOrder;
    }

    public Guid Id { get; }
    public string Name { get; }
    public int SortOrder { get; }
}

internal sealed class RenameMaterialFolderRequest
{
    public string Name { get; init; } = string.Empty;
}

internal sealed class RenameMaterialFolderResponse
{
    public RenameMaterialFolderResponse(
        Guid id,
        string name,
        int sortOrder)
    {
        Id = id;
        Name = name;
        SortOrder = sortOrder;
    }

    public Guid Id { get; }
    public string Name { get; }
    public int SortOrder { get; }
}

/// <summary>
/// Nova nadređena fascikla (US-08); <see cref="MaterialFolder.RootId"/> = koren izvođenja.
/// Izostavljeno polje se razlikuje od korena, isto kao u <see cref="MoveMaterialToFolderRequest"/>.
/// </summary>
internal sealed class MoveMaterialFolderRequest
{
    private readonly Guid _parentFolderId;

    public Guid ParentFolderId
    {
        get => _parentFolderId;
        init
        {
            _parentFolderId = value;
            IsParentFolderIdProvided = true;
        }
    }

    [JsonIgnore]
    public bool IsParentFolderIdProvided { get; private init; }
}

/// <summary>
/// Odredište premeštanja materijala (US-06); <see cref="MaterialFolder.RootId"/> = koren izvođenja.
/// JSON čitač postavlja <see cref="FolderId"/> samo kad polje postoji u telu zahteva, pa se
/// izostavljeno polje razlikuje od izričito izabranog korena.
/// </summary>
internal sealed class MoveMaterialToFolderRequest
{
    private readonly Guid _folderId;

    public Guid FolderId
    {
        get => _folderId;
        init
        {
            _folderId = value;
            IsFolderIdProvided = true;
        }
    }

    [JsonIgnore]
    public bool IsFolderIdProvided { get; private init; }
}

/// <summary>Koren strukture: fascikle i materijali koji nisu ni u jednoj fascikli (ST-010, US-04).</summary>
internal sealed class MaterialStructureResponse
{
    public MaterialStructureResponse(
        IReadOnlyList<MaterialFolderResponse> folders,
        IReadOnlyList<StructureMaterialResponse> materials)
    {
        Folders = folders;
        Materials = materials;
    }

    public IReadOnlyList<MaterialFolderResponse> Folders { get; }
    public IReadOnlyList<StructureMaterialResponse> Materials { get; }
}

internal sealed class MaterialFolderResponse
{
    public MaterialFolderResponse(
        Guid id,
        string name,
        IReadOnlyList<MaterialFolderResponse> folders,
        IReadOnlyList<StructureMaterialResponse> materials)
    {
        Id = id;
        Name = name;
        Folders = folders;
        Materials = materials;
    }

    public Guid Id { get; }
    public string Name { get; }
    public IReadOnlyList<MaterialFolderResponse> Folders { get; }
    public IReadOnlyList<StructureMaterialResponse> Materials { get; }

    public static MaterialFolderResponse From(MaterialFolderNode folder) =>
        new(
            folder.Id,
            folder.Name,
            folder.Folders.Select(From).ToArray(),
            folder.Materials.Select(StructureMaterialResponse.From).ToArray());
}

/// <summary>Stanje je tekst (<c>Draft</c>, <c>Published</c>, <c>Withdrawn</c>), kao kod kreiranja materijala.</summary>
internal sealed class StructureMaterialResponse
{
    public StructureMaterialResponse(Guid id, string name, string publicationState)
    {
        Id = id;
        Name = name;
        PublicationState = publicationState;
    }

    public Guid Id { get; }
    public string Name { get; }
    public string PublicationState { get; }

    public static StructureMaterialResponse From(StaffMaterialListItem material) =>
        new(material.Id, material.Name, material.PublicationState.ToString());
}

/// <summary>Koren strukture koju vidi student (ST-010, struktura za studenta).</summary>
internal sealed class StudentMaterialStructureResponse
{
    public StudentMaterialStructureResponse(
        IReadOnlyList<StudentMaterialFolderResponse> folders,
        IReadOnlyList<StudentStructureMaterialResponse> materials)
    {
        Folders = folders;
        Materials = materials;
    }

    public IReadOnlyList<StudentMaterialFolderResponse> Folders { get; }
    public IReadOnlyList<StudentStructureMaterialResponse> Materials { get; }
}

internal sealed class StudentMaterialFolderResponse
{
    public StudentMaterialFolderResponse(
        Guid id,
        string name,
        IReadOnlyList<StudentMaterialFolderResponse> folders,
        IReadOnlyList<StudentStructureMaterialResponse> materials)
    {
        Id = id;
        Name = name;
        Folders = folders;
        Materials = materials;
    }

    public Guid Id { get; }
    public string Name { get; }
    public IReadOnlyList<StudentMaterialFolderResponse> Folders { get; }
    public IReadOnlyList<StudentStructureMaterialResponse> Materials { get; }

    public static StudentMaterialFolderResponse From(MaterialFolderNode folder) =>
        new(
            folder.Id,
            folder.Name,
            folder.Folders.Select(From).ToArray(),
            folder.Materials.Select(StudentStructureMaterialResponse.From).ToArray());
}

/// <summary>Bez stanja objave: student vidi samo objavljene materijale.</summary>
internal sealed class StudentStructureMaterialResponse
{
    public StudentStructureMaterialResponse(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; }
    public string Name { get; }

    public static StudentStructureMaterialResponse From(StaffMaterialListItem material) =>
        new(material.Id, material.Name);
}
