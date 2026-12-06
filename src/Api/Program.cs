using Api;
using Api.Access;
using Api.Courses;
using Api.Users;
using Application.Access;
using Application.Auth;
using Application.Courses;
using Application.Sessions;
using Application.Time;
using Application.Users;
//using Domain.Users;
//using Infrastructure.Auth;
using Infrastructure.Demo;
using Infrastructure.Security;
using Infrastructure.Sessions;
using Infrastructure.Time;
using Infrastructure.Users;

var builder = WebApplication.CreateBuilder(args);

// Composition root: spoljašnji sloj bira implementaciju ugovora.
builder.Services.AddSingleton<ICourseReader>(_ => DemoData.CreateCourseReader());
builder.Services.AddScoped<ListCoursesHandler>();
builder.Services.AddScoped<SearchCoursesHandler>();
builder.Services.AddScoped<GetCourseHandler>();

// ST-003 Aktivacija predmeta
builder.Services.AddSingleton<ICourseStatusRepository>(_ => DemoData.CreateCourseStatusRepository());
builder.Services.AddScoped<ActivateCourseHandler>();
builder.Services.AddScoped<DeactivateCourseHandler>();
builder.Services.AddScoped<AuthorizeRequestHandler>();
builder.Services.AddScoped<IRequestIdentityResolver, SessionRequestIdentityResolver>();

// ST-002 osnova: heširanje lozinki i jedinstven izvor vremena
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<IClock, SystemClock>();

// ST-002 osnova (ADR-0007): jedno skladište korisnika za prijavu, promenu lozinke,
// aktivaciju i proveru ovlašćenja. Sa "Users:JsonDataDirectory" čuva se u korisnici.json.
builder.Services.AddSingleton(sp =>
{
    string? dir = sp.GetRequiredService<IConfiguration>()["Users:JsonDataDirectory"];
    string? file = string.IsNullOrWhiteSpace(dir)
        ? null
        : Path.Combine(sp.GetRequiredService<IWebHostEnvironment>().ContentRootPath, dir, "korisnici.json");
    return new JsonUserRepository(file, () =>
    {
        var users = DemoData.CreateUsers(sp.GetRequiredService<IPasswordHasher>());
        // ST-002: demo nalog "novi.nalog" dobija aktivacioni token za ručno isprobavanje.
        DemoData.IssueDemoActivationToken(users,
            sp.GetRequiredService<ISessionTokenProvider>(), sp.GetRequiredService<IClock>());
        return users;
    });
});
builder.Services.AddSingleton<IUserRepository>(sp => sp.GetRequiredService<JsonUserRepository>());
builder.Services.AddSingleton<IUserLookup>(sp => sp.GetRequiredService<JsonUserRepository>());
builder.Services.AddSingleton<IAccountReader>(sp => sp.GetRequiredService<JsonUserRepository>());
builder.Services.AddSingleton<LoginHandler>();

// ST-002 Aktivacija naloga: isti skup naloga kao prijava, pa prijava odmah vidi novu lozinku.
builder.Services.AddSingleton<IAccountActivationRepository>(
    sp => sp.GetRequiredService<JsonUserRepository>());
builder.Services.AddScoped<ActivateAccountHandler>();

// Odjava i promena sopstvene lozinke

builder.Services.AddSingleton<IPasswordAccountRepository>(
    sp => sp.GetRequiredService<JsonUserRepository>());
builder.Services.AddSingleton<InMemorySessionRevoker>();
builder.Services.AddSingleton<ISessionRevoker>(
    sp => sp.GetRequiredService<InMemorySessionRevoker>());
builder.Services.AddScoped<LogoutHandler>();
builder.Services.AddScoped<ChangePasswordHandler>();

// ST-002 Sesija: neprozirni nasumični token, na serveru se čuva samo njegov heš.
builder.Services.AddSingleton(new SessionSettings(TimeSpan.FromHours(8)));
builder.Services.AddSingleton<InMemorySessionStore>();
builder.Services.AddSingleton<ISessionStore>(sp => new RevocationAwareSessionStore(
    sp.GetRequiredService<InMemorySessionStore>(),
    sp.GetRequiredService<InMemorySessionRevoker>()));
builder.Services.AddSingleton<ISessionTokenProvider, SecureSessionTokenProvider>();
builder.Services.AddSingleton<ISessionIssuer, SessionIssuer>();
builder.Services.AddSingleton<ResolveSessionHandler>();

var app = builder.Build();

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

// ST-003 Aktivacija predmeta
app.MapCourseEndpoints();

// ST-002 Prijava. Endpoint je tanak: prevodi HTTP u komandu i ishod u status.
// Poslovna pravila su u LoginHandler-u.
app.MapPost("/api/auth/login", async (
    LoginRequest request,
    LoginHandler handler,
    CancellationToken cancellationToken) =>
{
    var result = await handler.HandleAsync(
        new LoginCommand(request.Username, request.Password), cancellationToken);

    if (result.Succeeded)
    {
        return Results.Ok(new LoginResponse(
            result.Session!.Token, result.Session.ExpiresAt, result.Identity!));
    }

    return result.Failure switch
    {
        LoginFailure.InvalidInput =>
            Results.BadRequest(new { error = "Korisničko ime i lozinka su obavezni." }),
        // Ista poruka za nepoznato ime, pogrešnu lozinku i neaktivan nalog (ST-002).
        _ => Results.Json(new { error = "Neuspešna prijava." },
            statusCode: StatusCodes.Status401Unauthorized)
    };
});

// Odjava i promena sopstvene lozinke
app.MapAccountEndpoints();

// ST-002 Sesija: proverava token iz zaglavlja "Authorization: Bearer ...".
// Dijagnostički endpoint za proveru sesije;
app.MapGet("/api/auth/session", async (
    HttpRequest request,
    ResolveSessionHandler handler,
    CancellationToken cancellationToken) =>
{
    Guid? userId = await handler.HandleAsync(BearerToken.Read(request), cancellationToken);

    return userId is null
        ? Results.Json(new { error = "Sesija ne važi." },
            statusCode: StatusCodes.Status401Unauthorized)
        : Results.Ok(new { userId });
});

app.Run();

/// <summary>HTTP ulaz prijave.</summary>
public sealed record LoginRequest(string? Username, string? Password);

/// <summary>HTTP izlaz uspešne prijave: token (vidi se samo ovde), rok isteka i identitet.</summary>
public sealed record LoginResponse(
    string Token,
    DateTimeOffset ExpiresAt,
    AuthenticatedIdentity Identity);

/// <summary>Omogućava integracionim testovima da pokrenu aplikaciju.</summary>
public partial class Program { }
