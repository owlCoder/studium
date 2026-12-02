
using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Api.Materials;
using Api.Courses;
using Application.Courses;
using Infrastructure.Courses;
using Application.Dashboard;
using Domain.Dashboard;
using Domain.Courses;
using Infrastructure.Dashboard;
using Application.Engagements;
using Application.Enrollments;
using Application.Identity;
using Application.Access;
using Application.Assignments;
using Domain.Staff;
using Infrastructure.Assignments;
using Infrastructure.Demo;
using Application.Users;
using Infrastructure.Users;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Application.Activities;
using Application.Home;
using Infrastructure.Activities;
// Iz main (ST-006 i drugi timovi)
using Api.Authentication;
using Application.Interfaces;
using Application.Materials;
using Application.Services;
using Infrastructure.Materials;
using Infrastructure.Repositories;
using Application.Submissions;
using Infrastructure.Submissions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<InMemoryCourseStore>();
builder.Services.AddSingleton<
    ICourseCreationRepository,
    InMemoryCourseCreationRepository>();
builder.Services.AddScoped<CreateCourseHandler>();
builder.Services.AddSingleton<ICourseReader>(_ => DemoData.CreateCourseReader());
builder.Services.AddScoped<ListCoursesHandler>();

// ST-003: izmena predmeta.
builder.Services.AddSingleton<ICourseRepository>(_ =>
    new InMemoryCourseRepository(new[]
    {
        new Course(DemoData.ErsId, "ERS", "Elementi razvoja softvera"),
        new Course(DemoData.OibId, "OIB", "Osnove informacione bezbednosti")
    }));
builder.Services.AddSingleton<ICourseOfferingLookup>(_ => DemoData.CreateCourseOfferingLookup());
builder.Services.AddScoped<UpdateCourseHandler>();

builder.Services.AddSingleton<IUserRepository>(_ => new InMemoryUserRepository(DemoUsers.Seed()));
builder.Services.AddScoped<AdministratorGuard>();
builder.Services.AddScoped<SearchCoursesHandler>();
builder.Services.AddScoped<GetCourseHandler>();

// Iz main (ST-006): upisi i pristup izvođenju preko kontrolera.
builder.Services.AddControllers();
builder.Services.AddSingleton<IEnrollmentRepository>(
    _ => new EnrollmentRepository(DemoData.CreateEnrollments()));
builder.Services.AddSingleton<IOfferingAccessReader>(_ => DemoData.CreateOfferingAccessReader());
builder.Services.AddScoped<EnrollmentService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<InMemoryAssignmentDraftWriter>();
builder.Services.AddSingleton<IAssignmentDraftWriter>(
    services => services.GetRequiredService<InMemoryAssignmentDraftWriter>());
builder.Services.AddSingleton<IAssignmentRepository>(
    services => services.GetRequiredService<InMemoryAssignmentDraftWriter>());
builder.Services.AddScoped<IAssignmentCreationAccess>(services =>
{
    var user = services.GetRequiredService<IHttpContextAccessor>().HttpContext?.User;
    var offeringAccess = services.GetRequiredService<IOfferingAccessReader>();
    var usesSession = user?.Identity?.AuthenticationType == SessionAuthenticationHandler.SchemeName;
    if (usesSession)
    {
        // Sesija daje identitet, a uloga nastavnika se proverava za traženo izvođenje.
        offeringAccess = new SessionAssignmentOfferingAccess(services.GetRequiredService<IStaffOfferingsReader>());
    }

    UserContext? currentUser = null;
    if (user?.Identity?.IsAuthenticated == true &&
        (usesSession || user.IsInRole(nameof(UserRole.Teacher))) &&
        Guid.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) &&
        userId != Guid.Empty)
    {
        currentUser = new UserContext(userId, UserRole.Teacher);
    }

    return new AssignmentCreationAccess(currentUser, offeringAccess);
});
builder.Services.AddScoped<CreateAssignmentHandler>();

// US-7.6: registar podržanih funkcija (ST-007)
builder.Services.AddSingleton<FeatureRegistry>(_ => SupportedFeatures.CreateRegistry());
builder.Services.AddScoped<FilterSupportedActivitiesHandler>();
// US-7.1: izvođenja na koja je student upisan
builder.Services.AddSingleton<IStudentOfferingsReader>(_ => DemoData.CreateStudentOfferingsReader());
builder.Services.AddScoped<ListStudentOfferingsHandler>();

// US-7.2: izvođenja na kojima je korisnik angažovan, uz listu upisa iz US-7.1
builder.Services.AddSingleton<IStaffOfferingsReader>(_ => DemoData.CreateStaffOfferingsReader());
builder.Services.AddScoped<ListMyOfferingsHandler>();

// US-7.3: pravo pravilo otvorene aktivnosti
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<InMemoryActivityStore>();
builder.Services.AddSingleton<IActivityReader>(sp => sp.GetRequiredService<InMemoryActivityStore>());
builder.Services.AddSingleton<IActivitySubmissionReader>(sp => sp.GetRequiredService<InMemoryActivityStore>());
builder.Services.AddSingleton<IIndividualDeadlineReader>(sp => sp.GetRequiredService<InMemoryActivityStore>());
builder.Services.AddSingleton<IOpenActivityCounter, OpenActivityCounter>();

// US-7.4: servis početnog pregleda
builder.Services.AddScoped<GetHomeOverviewHandler>();

// US-7.10: veze ka svakom otvorenom zadatku i provera ovlašćenja pri otvaranju veze
builder.Services.AddSingleton<IOpenTaskLinkReader, OpenTaskLinkReader>();
builder.Services.AddScoped<CheckContentAccessHandler>();

// US-7.5: identitet iz sesije.
builder.Services.AddSingleton<InMemorySessionReader>();
builder.Services.AddSingleton<ISessionReader>(sp => sp.GetRequiredService<InMemorySessionReader>());
builder.Services.AddSingleton<InMemoryAccountStatusReader>();
builder.Services.AddSingleton<IAccountStatusReader>(sp => sp.GetRequiredService<InMemoryAccountStatusReader>());
builder.Services.AddScoped<ResolveSessionUserHandler>();

// Integracija ST-007 i main.
const string DefaultScheme = "StudiumOrDemo";
const string SessionOnlyPolicy = HomeEndpoints.SessionOnlyPolicy;

builder.Services
    .AddAuthentication(DefaultScheme)
    .AddPolicyScheme(DefaultScheme, DefaultScheme, options =>
    {
        options.ForwardDefaultSelector = context =>
            context.Request.Headers.Authorization.ToString()
                .StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? SessionAuthenticationHandler.SchemeName
                : DemoAuthHandler.SchemeName;
    })
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(
        SessionAuthenticationHandler.SchemeName, _ => { })
    .AddScheme<AuthenticationSchemeOptions, DemoAuthHandler>(
        DemoAuthHandler.SchemeName, _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(SessionOnlyPolicy, policy => policy
        .AddAuthenticationSchemes(SessionAuthenticationHandler.SchemeName)
        .RequireAuthenticatedUser());
});

// ST-009: memorijsko skladište materijala.
builder.Services.AddSingleton<IMaterialRepository, InMemoryMaterialRepository>();
builder.Services.AddScoped<CreateMaterialHandler>();
builder.Services.AddSingleton<IOfferingStaffChecker>(_ => new InMemoryOfferingStaffChecker());

var attachmentSection = builder.Configuration.GetSection("MaterialAttachments");
var attachmentPolicy = AttachmentUploadPolicy.Create(
    attachmentSection.GetSection("AllowedExtensions").Get<string[]>(),
    attachmentSection.GetValue<long>("MaxSizeInBytes"));
if (attachmentPolicy.IsFailure)
{
    // TODO(ST-009 Result): otvoreno pitanje iz ADR-0005 – kako zaustaviti pokretanje bez izuzetka.
    // Do odluke se postupa isto kao za 'MaterialAttachments:StorageRootPath' ispod.
    throw new InvalidOperationException(attachmentPolicy.Error.Message);
}
builder.Services.AddSingleton(attachmentPolicy.Value);

var storageRootPath = attachmentSection.GetValue<string>("StorageRootPath");
if (string.IsNullOrWhiteSpace(storageRootPath))
{
    throw new InvalidOperationException(
        "Nije zadat 'MaterialAttachments:StorageRootPath' (direktorijum za priloge).");
}
builder.Services.AddSingleton<IAttachmentFileStorage>(new LocalDiskAttachmentFileStorage(
    Path.Combine(builder.Environment.ContentRootPath, storageRootPath)));
builder.Services.AddSingleton<IMaterialAttachmentRepository, InMemoryMaterialAttachmentRepository>();
builder.Services.AddScoped<AttachFileToMaterialHandler>();
builder.Services.AddScoped<UploadMaterialAttachmentsHandler>();
builder.Services.AddScoped<RemoveMaterialAttachmentHandler>();

builder.Services.AddSingleton<IMaterialExternalLinkRepository, InMemoryMaterialExternalLinkRepository>();
builder.Services.AddScoped<AddMaterialExternalLinkHandler>();

builder.Services.AddSingleton<ISubmissionRepository, InMemorySubmissionRepository>();
builder.Services.AddScoped<ICurrentUser, HttpCurrentStudent>();
builder.Services.AddScoped<GetOwnSubmissionHandler>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

if (app.Environment.IsDevelopment())
{
    var demoToken = DemoSession.StartForDemoStudent(
        app.Services.GetRequiredService<InMemorySessionReader>(),
        app.Services.GetRequiredService<InMemoryAccountStatusReader>());
    app.Logger.LogInformation("Demo token sesije studenta (samo Development): {DemoToken}", demoToken);

    var sessions = app.Services.GetRequiredService<InMemorySessionReader>();
    var accounts = app.Services.GetRequiredService<InMemoryAccountStatusReader>();
    app.Logger.LogInformation("Demo token sesije nastavnika (samo Development): {DemoToken}",
        DemoSession.StartForDemoTeacher(sessions, accounts));
    app.Logger.LogInformation("Demo token sesije asistentkinje (samo Development): {DemoToken}",
        DemoSession.StartForDemoAssistant(sessions, accounts));

    DemoActivities.Seed(
        app.Services.GetRequiredService<InMemoryActivityStore>(),
        app.Services.GetRequiredService<TimeProvider>());
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Iz main (ST-006): kontroleri.
app.MapControllers();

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

app.MapGet("/courses/{id:guid}", async (
    Guid id,
    GetCourseHandler handler,
    CancellationToken cancellationToken) =>
{
    var course = await handler.HandleAsync(id, cancellationToken);

    return course is null
        ? Results.NotFound(new { error = "Predmet ne postoji." })
        : Results.Ok(course);
});

// ST-003: endpoint za izmenu predmeta.
app.MapCourseEndpoints();


// ST-007: endpointi početnog pregleda (US-7.1, 7.2, 7.4, 7.5, 7.6, 7.10) su u src/Api/Home/HomeEndpoints.cs.
app.MapHomeEndpoints();


// ST-009: endpointi za nastavne materijale i priloge (src/Api/Materials/MaterialEndpoints.cs).
app.MapMaterialEndpoints();

if (DemoAuthHandler.IsAllowedEnvironment(app.Environment) &&
    app.Configuration.GetValue<bool>("DemoSubmissions"))
{
    await app.Services.GetRequiredService<ISubmissionRepository>()
        .AddAsync(SubmissionDemoData.CreateSubmission());
}

app.Run();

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
