
using Api.Users;
using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Api.Materials;
using Api.Reviews;
using Api.Courses;
using Api.TeachingSessions;
using Application.Courses;
using Application.Users;
using Infrastructure.Courses;
using Application.Dashboard;
using Domain.Dashboard;
using Infrastructure.Dashboard;
using Application.Engagements;
using Application.Enrollments;
using Application.Identity;
using Application.Access;
using Application.Search;
using Application.Assignments;
using Domain.Staff;
using Infrastructure.Assignments;
using Infrastructure.Demo;
using Infrastructure.Users;
using Infrastructure.Identity;
using Infrastructure.Activities;
using Application.Interfaces;

// ST-006: upis studenta na izvođenje
using Application.CourseEnrollments;
using Infrastructure.CourseEnrollments;
using Api.CourseEnrollments;

using Application.Submissions;
using Infrastructure.Submissions;
using Api.Submissions;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<InMemoryCourseStore>(_ => DemoData.CreateCourseStore());
builder.Services.AddSingleton<
    ICourseCreationRepository,
    InMemoryCourseCreationRepository>();
builder.Services.AddScoped<CreateCourseHandler>();
builder.Services.AddSingleton<ICourseReader, InMemoryCourseStoreReader>();
builder.Services.AddScoped<ListCoursesHandler>();
builder.Services.AddSingleton<IUserRepository>(_ => new InMemoryUserRepository(DemoUsers.Seed()));
builder.Services.AddScoped<AdministratorGuard>();
builder.Services.AddSingleton<IActivationCodeRepository, InMemoryActivationCodeRepository>();
builder.Services.AddScoped<IssueActivationCodeHandler>();
builder.Services.AddScoped<ActivateWithCodeHandler>();
var app = builder.Build();

// US-7.7: početna strana (wwwroot/index.html) i njeni statički fajlovi.
// Stranica ne sadrži podatke; kartice dobija tek preko zaštićenog GET /pocetna.
app.UseDefaultFiles();
app.UseStaticFiles();

// US-7.7: samo u Development okruženju pravi se sesija demo studenta,
// da se kartice mogu prikazati dok ST-002 ne uvede prijavu.
if (app.Environment.IsDevelopment())
{
    var demoToken = DemoSession.StartForDemoStudent(
        app.Services.GetRequiredService<InMemorySessionReader>(),
        app.Services.GetRequiredService<InMemoryAccountStatusReader>());
    app.Logger.LogInformation("Demo token sesije studenta (samo Development): {DemoToken}", demoToken);


    // US-7.8: demo nastavnik i asistentkinja, da se vidi sekcija „Predajem” sa oznakom uloge.
    var sessions = app.Services.GetRequiredService<InMemorySessionReader>();
    var accounts = app.Services.GetRequiredService<InMemoryAccountStatusReader>();
    app.Logger.LogInformation("Demo token sesije nastavnika (samo Development): {DemoToken}",
        DemoSession.StartForDemoTeacher(sessions, accounts));
    app.Logger.LogInformation("Demo token sesije asistentkinje (samo Development): {DemoToken}",
        DemoSession.StartForDemoAssistant(sessions, accounts));

    // ST-013 (tim 8): demo zadatak na ERS (10 studenata, 7 predaja, 4 pregledane) za demo nastavnika.
    SubmissionReviewDemo.Seed(
        app.Services.GetRequiredService<InMemorySubmissionReviewStore>(),
        DemoActivities.ErsOfferingId);

    // US-7.10: demo zadaci na ERS (jedan objavljen, jedan nacrt), da se vide veze ka zadacima.
    DemoActivities.Seed(
        app.Services.GetRequiredService<InMemoryActivityStore>(),
        app.Services.GetRequiredService<TimeProvider>());

}


// US-7.5: svaki zahtev prolazi proveru sesije pre endpointa.
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Iz main (ST-006): kontroleri, npr. EnrollmentsController ([Authorize], prijava preko Demo šeme).
app.MapControllers();


// ST001 endpoint za korisnika je u src/Api/Users/UserEndpoints.cs
app.MapUserEndpoints();


// ST-006: endpoint za upis studenta je u src/Api/CourseEnrollments/EnrollmentEndpoints.cs.
app.MapEnrollmentEndpoints();

// Javno dostupan demonstracioni endpoint, bez autentifikacije:
// ne predstavlja funkcionalnost ST-003 i ne koristiti ga za stvarne podatke.
app.MapGet("/demo/courses", async (
    ListCoursesHandler handler,
    CancellationToken cancellationToken) =>
{
    var courses = await handler.HandleAsync(cancellationToken);
    return Results.Ok(courses);
});
app.MapActivationEndpoints();
app.Run();


// US-7.5: omogućava HTTP testove preko WebApplicationFactory<Program>.
public partial class Program { }

file sealed class SessionAssignmentOfferingAccess(IStaffOfferingsReader staffOfferings) : IOfferingAccessReader
{
    public async Task<bool> IsTeacherOfOfferingAsync(Guid teacherId, Guid offeringId)
    {
        var offerings = await staffOfferings.ListActiveForUserAsync(teacherId);
        return offerings.Any(offering => offering.OfferingId == offeringId &&
            (offering.Role == Responsibility.ResponsibleTeacher || offering.Role == Responsibility.Teacher));
    }
}
