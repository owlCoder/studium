using Application.Courses;
using Infrastructure.Demo;
using Studium.Application.ST015.Queries;
using Studium.Domain.ST015.Repositories;
using Studium.Infrastructure.ST015;
using Studium.Domain.ST016.Repositories;
using Studium.Infrastructure.ST016.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Composition root: spoljašnji sloj bira implementaciju ugovora.
builder.Services.AddSingleton<ICourseReader>(_ => DemoData.CreateCourseReader());
builder.Services.AddScoped<ListCoursesHandler>();
builder.Services.AddScoped<SearchCoursesHandler>();

// Registracija kontrolera, MediatR-a, repozitorijuma i autentifikacije za ST-015
builder.Services.AddScoped<IRokoviRepository, FailClosedRokoviRepository>();
builder.Services.AddScoped<ICalendarReadRepository, InMemoryCalendarReadRepository>();
builder.Services.AddControllers();
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(GetPrimenljiviRokQuery).Assembly));

builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies");
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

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

app.MapControllers();

app.Run();

public partial class Program { }