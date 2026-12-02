using Api;
using Application;
using Application.Courses;
using Application.Groups;
using Application.ContentAudience;
using Infrastructure;
using Infrastructure.Demo;
using Infrastructure.Groups;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<ICourseReader>(_ => DemoData.CreateCourseReader());
builder.Services.AddScoped<ListCoursesHandler>();
builder.Services.AddScoped<SearchCoursesHandler>();

builder.Services.AddSingleton<IGroupMembershipRepository, InMemoryGroupMembershipRepository>();

/* ---------- ST-019: provere postojanja grupe i statusa studenta ----------
 * Okruzenje se odlucuje pri razresavanju servisa (IHostEnvironment), a ne pri registraciji,
 * pa ishod uvek prati stvarno okruzenje domacina.
 *
 *  - IGroupLookup: stvarna provera nad portom IGroupRepository (nema "uvek true").
 *  - IGroupRepository: demo grupe se ucitavaju samo u Development/Testing; u ostalim
 *    okruzenjima je prazan, pa nijedna grupa "ne postoji" dok se ne poveze pravi izvor.
 *  - IStudentLookup: u ovom repozitorijumu ne postoji pravi izvor korisnika/studenata (to je
 *    posao drugog zahteva), pa je u Development/Testing demo spisak poznatih studenata, a u
 *    ostalim okruzenjima provera odbija sve (fail-closed) dok se ne poveze pravi port.
 * ------------------------------------------------------------------------- */
builder.Services.AddSingleton<IGroupRepository>(sp =>
    new InMemoryGroupRepository(
        DemoAdapterPolicy.IsAllowed(sp.GetRequiredService<IHostEnvironment>())
            ? DemoData.CreateGroups()
            : Array.Empty<Domain.Entities.Group>()));

builder.Services.AddSingleton<IGroupLookup, RepositoryGroupLookup>();

builder.Services.AddSingleton<IStudentLookup>(sp =>
{
    if (DemoAdapterPolicy.IsAllowed(sp.GetRequiredService<IHostEnvironment>()))
    {
        return new DemoStudentLookup();
    }

    return new UnavailableStudentLookup();
});
/* -------------------------------------------------------------------------- */

builder.Services.AddScoped<AddStudentToGroupHandler>();
builder.Services.AddScoped<RemoveStudentFromGroupHandler>();
builder.Services.AddScoped<ListStudentGroupsHandler>();

// Sprint 2: MĆ, SČ, KG, ID, AO, LP (jedna linija; vidi Sprint2Registration.cs)
builder.Services.AddSprint2Features();

builder.Services.AddScoped<Application.Content.IContentReader, Infrastructure.Content.DummyContentReader>();
builder.Services.AddScoped<Application.Groups.IStudentGroupReader, Infrastructure.Groups.DummyStudentGroupReader>();
builder.Services.AddScoped<Application.Content.GetStudentContentHandler>();

/* ---------- AUTENTIFIKACIJA: SAMO KT1 (nije produkcioni tok) ----------
 * "TestScheme" je privremena cookie sema bez ikakvog toka izdavanja identiteta: ovaj modul nema
 * login endpoint ni izdavanje sesije, pa u stvarnom hostu NIJEDAN zahtev ne dobija identitet i
 * svi zasticeni endpointi vracaju 401 (fail-closed). Identitet iz zaglavlja (X-Test-User /
 * X-Test-Role) postoji samo u testovima, preko TestAuthenticationHandler-a.
 *
 * Stvarna autentifikacija (ST-002) nije u main grani: nalazi se na grani feature/st-002-prijava
 * (LoginHandler, /api/auth/login) i ne izdaje sesiju. Povezivanje se dogovara sa timom ST-002;
 * ovaj PR ga namerno ne uvodi. Naziv seme se ne menja da se ne bi sudarale paralelne izmene.
 * Kada se poveze ST-002, ovaj blok se zamenjuje, a testovi u RealAuthenticationHostTests
 * (401 bez stvarnog identiteta) treba da ostanu zeleni.
 * ----------------------------------------------------------------------- */

builder.Services.AddAuthentication("TestScheme")
    .AddCookie("TestScheme", options =>
    {
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("GroupOwnerPolicy", policy =>
        policy.RequireAuthenticatedUser());
});

/* ---------- ST-020: publika nastavnog sadrzaja ---------- */
builder.Services.AddSingleton<IContentTargetAudienceRepository, InMemoryContentTargetAudienceRepository>();
builder.Services.AddScoped<SetContentTargetAudienceHandler>();

// Priča NP: validacija ciljnih grupa je stvarna (nad IGroupRepository) u svim okruzenjima;
// grupa mora da postoji i da pripada izvodjenju sadrzaja. Nema vise demo varijante "uvek true".
builder.Services.AddSingleton<IGroupLookupForAudience, RepositoryGroupLookupForAudience>();

// DEMO: ovaj lookup dozvoljava sve nad sadrzajem, zato ga registrujemo samo u Development okruzenju.
// Prava provera vlasnistva nad sadrzajem dolazi iz modula ST-008/ST-019 (tudji zadaci).
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IContentLookupForAudience, DemoContentLookup>();
}
/* -------------------------------------------------------- */

var app = builder.Build();

if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

if (!DemoAdapterPolicy.IsAllowed(app.Environment))
    {
        app.Logger.LogWarning(
            "Autentifikacija je KT1-only (nema izdavanja identiteta): zasticeni endpointi vracaju 401 " +
            "dok se ne poveze ST-002. Demo adapteri su iskljuceni u okruzenju {Environment}.",
            app.Environment.EnvironmentName);
    }

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

/* ---------- Postojece rute (ugovor iz main grane; ne menjati uz ST-019/ST-020) ---------- */
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Javno dostupan demonstracioni endpoint, bez autentifikacije:
// ne predstavlja funkcionalnost ST-003 i ne koristiti ga za stvarne podatke.
app.MapGet("/demo/courses", async (
    ListCoursesHandler handler,
    CancellationToken cancellationToken) =>
{
    var courses = await handler.HandleAsync(cancellationToken);
    return Results.Ok(courses);
});

app.MapGet("/courses", async (
    string? query,
    SearchCoursesHandler handler,
    CancellationToken cancellationToken) =>
{
    var courses = await handler.HandleAsync(query, cancellationToken);
    return Results.Ok(courses);
});
/* ------------------------------------------------------------------------------------- */

app.MapGet("/api/courses/{courseId}/content", async (
    Guid courseId,
    Guid studentId,
    Application.Content.GetStudentContentHandler handler,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    // 1. Provera da li je korisnik ulogovan
    if (!httpContext.User.Identity?.IsAuthenticated ?? true)
    {
        return Results.Unauthorized();
    }

    // 2. Provera da li student pokušava da čita tudji sadržaj
    var userIdClaim = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var authenticatedUserId) || authenticatedUserId != studentId)
    {
        return Results.Forbid();
    }

    var query = new Application.Content.GetStudentContentQuery(studentId, courseId);
    var result = await handler.Handle(query, ct);
    return Results.Ok(result);
}).RequireAuthorization();


bool IsUserOwnerOfGroup(
    System.Security.Claims.ClaimsPrincipal user,
    Guid groupId)
{
    if (!user.Identity?.IsAuthenticated ?? true)
        return false;

    if (user.IsInRole("Admin"))
        return true;

    var allowedGroupClaim = user.FindFirst("AllowedGroup");

    return allowedGroupClaim != null &&
           Guid.TryParse(allowedGroupClaim.Value, out var allowedId) &&
           allowedId == groupId;
}

app.MapPost("/groups/{groupId}/students", async (
    Guid groupId,
    MinimalApiAddStudentRequest request,
    AddStudentToGroupHandler handler,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    if (!IsUserOwnerOfGroup(httpContext.User, groupId))
    {
        return Results.Forbid();
    }

    try
    {
        var command = new AddStudentToGroupCommand(
            groupId, request.StudentId, request.StartDate);

        await handler.Handle(command, ct);

        return Results.Ok(new { message = "Student je uspešno dodat u grupu." });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(ex.Message);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(ex.Message);
    }
}).RequireAuthorization("GroupOwnerPolicy");

app.MapDelete("/groups/{groupId}/students/{studentId}", async (
    Guid groupId,
    Guid studentId,
    [FromBody] MinimalApiRemoveStudentRequest request,
    RemoveStudentFromGroupHandler handler,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    if (!IsUserOwnerOfGroup(httpContext.User, groupId))
    {
        return Results.Forbid();
    }

    try
    {
        var command = new RemoveStudentFromGroupCommand(
            groupId, studentId, request.EndDate);

        await handler.Handle(command, ct);

        return Results.Ok(new { message = "Članstvo studenta u grupi je uspešno završeno." });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(ex.Message);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(ex.Message);
    }
}).RequireAuthorization("GroupOwnerPolicy");

/* ---------- ST-020: endpoint (samo Development / demo) ---------- */
if (app.Environment.IsDevelopment())
{
    app.MapPost("/contents/{contentId:guid}/target-audience", async (
        Guid contentId,
        SetContentTargetAudienceRequest request,
        SetContentTargetAudienceHandler handler,
        HttpContext httpContext,
        CancellationToken ct) =>
    {
        var userIdClaim = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? httpContext.User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(userIdClaim, out var instructorId))
        {
            return Results.Unauthorized();
        }

        var command = new SetContentTargetAudienceCommand(
            ContentId: contentId,
            InstructorId: instructorId,
            IsForWholeCourseExecution: request.IsForWholeCourseExecution,
            TargetGroupIds: request.TargetGroupIds ?? new List<Guid>()
        );

        try
        {
            await handler.Handle(command, ct);
            return Results.Ok();
        }
        catch (ArgumentException ex) { return Results.BadRequest(ex.Message); }                      // 400
        catch (KeyNotFoundException ex) { return Results.NotFound(ex.Message); }                        // 404
        catch (UnauthorizedAccessException) { return Results.StatusCode(StatusCodes.Status403Forbidden); } // 403
        catch (InvalidOperationException ex) { return Results.Conflict(ex.Message); }                        // 409
    })
    .RequireAuthorization();

    // Sprint 2 (Development): dodatne rute priča koje se dodaju kroz Sprint2Registration.* fajlove (npr. AO).
    app.MapSprint2DevelopmentEndpoints();
}
/* ---------------------------------------------------------------- */

app.Run();

public record MinimalApiAddStudentRequest(Guid StudentId, DateTime StartDate);
public record MinimalApiRemoveStudentRequest(DateTime EndDate);

public class InMemoryContentTargetAudienceRepository : IContentTargetAudienceRepository
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, Domain.Entities.ContentTargetAudience> _storage = new();

    public Task AddOrUpdateAsync(Domain.Entities.ContentTargetAudience audience, CancellationToken cancellationToken)
    {
        _storage[audience.ContentId] = audience;
        return Task.CompletedTask;
    }

    public Task<Domain.Entities.ContentTargetAudience?> GetByContentIdAsync(Guid contentId, CancellationToken cancellationToken)
    {
        _storage.TryGetValue(contentId, out var audience);
        return Task.FromResult(audience);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

public class DemoContentLookup : IContentLookupForAudience
{
    public Task<bool> ExistsAsync(Guid contentId, CancellationToken cancellationToken) => Task.FromResult(true);
    public Task<Guid> GetCourseExecutionIdAsync(Guid contentId, CancellationToken cancellationToken) => Task.FromResult(DemoData.ErsCourseId);

    public Task<bool> CanInstructorEditContentAsync(Guid contentId, Guid instructorId, CancellationToken cancellationToken) => Task.FromResult(true);
}

public record SetContentTargetAudienceRequest(
    bool IsForWholeCourseExecution,
    List<Guid>? TargetGroupIds
);
/* -------------------------------------------------------------- */

public partial class Program { }