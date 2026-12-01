using Application.Courses;
using Application.Enrollments;
using Application.Works;
using Infrastructure.Demo;
using Domain.Works;

var builder = WebApplication.CreateBuilder(args);

// Composition root: spoljašnji sloj bira implementaciju ugovora.
builder.Services.AddSingleton<ICourseReader>(_ => DemoData.CreateCourseReader());
builder.Services.AddScoped<ListCoursesHandler>();
builder.Services.AddScoped<SearchCoursesHandler>();

//guard
builder.Services.AddScoped<EnrollmentGuard>();
builder.Services.AddScoped<IEnrollmentReader>(_ => new DemoEnrollmentReader());

//pregled starih radova
builder.Services.AddScoped<GetStudentWorksHandler>();
builder.Services.AddScoped<IStudentWorkRepository>(_ => new DemoStudentWorkRepository());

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

app.MapGet("/courses", async (
    string? query,
    SearchCoursesHandler handler,
    CancellationToken cancellationToken) =>
{
    var courses = await handler.HandleAsync(query, cancellationToken);
    return Results.Ok(courses);
});

//predaja rada (guard blokira ispisanog studenta)
app.MapPost("/offerings/{offeringId:guid}/works", async (
    Guid offeringId,
    SubmitWorkRequest request,
    EnrollmentGuard guard,
    IStudentWorkRepository workRepo,
    CancellationToken cancellationToken) =>
{
    var canSubmit = await guard.CanSubmitWorkAsync(
        offeringId, request.StudentId, cancellationToken);

    if (!canSubmit)
        return Results.BadRequest(
            "Student nema aktivno članstvo – predaja rada nije dozvoljena.");

    var work = new StudentWork(
        Guid.NewGuid(),
        request.StudentId,
        offeringId,
        request.Title,
        DateTimeOffset.UtcNow);

    await workRepo.AddAsync(work, cancellationToken);
    return Results.Ok(work);
});

//pregled starih radova (radi i za ispisane)
app.MapGet("/students/{studentId:guid}/works", async (
    Guid studentId,
    GetStudentWorksHandler handler,
    CancellationToken cancellationToken) =>
{
    var works = await handler.HandleAsync(studentId, cancellationToken);
    return Results.Ok(works);
});

app.Run();
