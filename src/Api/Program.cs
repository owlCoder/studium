
using System.Security.Claims;
using Api.Home;
using Api.Identity;
using Api.Materials;
using Api.Courses;
using Api.TeachingSessions;
using Application.Courses;
using Application.Users;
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
using Api.Authentication;
using Application.Interfaces;
using Application.Materials;
using Application.Services;
using Infrastructure.Materials;
using Infrastructure.Repositories;
using Application.CourseEnrollments;
using Infrastructure.CourseEnrollments;
using Api.CourseEnrollments;
using Application.Submissions;
using Infrastructure.Submissions;
using Application.Academic;
using Infrastructure.Academic;

var builder = WebApplication.CreateBuilder(args);

// ST-003: zajedničko memorijsko skladište predmeta.
builder.Services.AddSingleton<InMemoryCourseStore>(_ =>
{
    var store = new InMemoryCourseStore();
    var seedRepository = new InMemoryCourseCreationRepository(store);

    seedRepository.AddAsync(new Course(DemoData.ErsId, "ERS", "Elementi razvoja softvera")).GetAwaiter().GetResult();
    seedRepository.AddAsync(new Course(DemoData.OibId, "OIB", "Osnove informacione bezbednosti")).GetAwaiter().GetResult();

    return store;
});

builder.Services.AddSingleton<ICourseCreationRepository, InMemoryCourseCreationRepository>();
builder.Services.AddScoped<CreateCourseHandler>();

// Isti repository koristi se za čitanje, kreiranje i izmenu predmeta.
builder.Services.AddSingleton<InMemoryCourseRepository>();
builder.Services.AddSingleton<ICourseRepository>(sp => sp.GetRequiredService<InMemoryCourseRepository>());
builder.Services.AddSingleton<ICourseReader>(sp => sp.GetRequiredService<InMemoryCourseRepository>());
builder.Services.AddScoped<ListCoursesHandler>();
builder.Services.AddScoped<UpdateCourseHandler>();

// ST-004: zajedničko skladište izvođenja predmeta.
builder.Services.AddSingleton<InMemoryCourseOfferingRepository>();
builder.Services.AddSingleton<ICourseOfferingRepository>(sp => sp.GetRequiredService<InMemoryCourseOfferingRepository>());
builder.Services.AddSingleton<ICourseOfferingLookup>(sp => sp.GetRequiredService<InMemoryCourseOfferingRepository>());
builder.Services.AddSingleton<IOfferingStateReader>(sp => sp.GetRequiredService<InMemoryCourseOfferingRepository>());

// ST-004: skladište akademskih godina.
builder.Services.AddSingleton<InMemoryAcademicYearRepository>();
builder.Services.AddSingleton<IAcademicYearRepository>(sp => sp.GetRequiredService<InMemoryAcademicYearRepository>());
builder.Services.AddScoped<CreateCourseOfferingHandler>();

builder.Services.AddSingleton<IUserRepository>(_ => new InMemoryUserRepository(DemoUsers.Seed()));
builder.Services.AddScoped<AdministratorGuard>();
builder.Services.AddScoped<SearchCoursesHandler>();
builder.Services.AddScoped<GetCourseHandler>();

// ST-006: upisi i pristup izvođenju preko kontrolera.
builder.Services.AddControllers();
builder.Services.AddSingleton(_ => new InMemoryCourseEnrollmentRepository(DemoData.CreateEnrollments()));
builder.Services.AddSingleton<IEnrollmentRepository>(sp => sp.GetRequiredService<InMemoryCourseEnrollmentRepository>());
builder.Services.AddSingleton<ICourseEnrollmentRepository>(sp => sp.GetRequiredService<InMemoryCourseEnrollmentRepository>());
builder.Services.AddSingleton<IOfferingAccessReader>(_ => DemoData.CreateOfferingAccessReader());
builder.Services.AddScoped<EnrollmentService>();
builder.Services.AddScoped<EnrollStudentHandler>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<InMemoryAssignmentDraftWriter>();
builder.Services.AddSingleton<IAssignmentDraftWriter>(services => services.GetRequiredService<InMemoryAssignmentDraftWriter>());
builder.Services.AddSingleton<IAssignmentRepository>(services => services.GetRequiredService<InMemoryAssignmentDraftWriter>());
builder.Services.AddScoped<IAssignmentCreationAccess>(services =>
{
    var user = services.GetRequiredService<IHttpContextAccessor>().HttpContext?.User;
    var offeringAccess = services.GetRequiredService<IOfferingAccessReader>();
    var usesSession = user?.Identity?.AuthenticationType == SessionAuthenticationHandler.SchemeName;

    if (usesSession)
    {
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

// ST-007: registar podržanih funkcija.
var featureRegistry = SupportedFeatures.CreateRegistry();

if (!featureRegistry.IsSuccess)
{
    Console.Error.WriteLine($"Registar podržanih funkcija nije ispravan: {featureRegistry.Error}");
    Environment.ExitCode = 1;
    return;
}

builder.Services.AddSingleton(featureRegistry.Value!);
builder.Services.AddScoped<FilterSupportedActivitiesHandler>();

// US-7.1: izvođenja na koja je student upisan.
builder.Services.AddSingleton<IStudentOfferingsReader>(_ => DemoData.CreateStudentOfferingsReader());
builder.Services.AddScoped<ListStudentOfferingsHandler>();

// US-7.2: izvođenja na kojima je korisnik angažovan.
builder.Services.AddSingleton<IStaffOfferingsReader>(_ => DemoData.CreateStaffOfferingsReader());
builder.Services.AddScoped<IMyOfferingsQuery, ListMyOfferingsHandler>();

// US-7.3: pravo pravilo otvorene aktivnosti.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<InMemoryActivityStore>();
builder.Services.AddSingleton<IActivityReader>(sp => sp.GetRequiredService<InMemoryActivityStore>());
builder.Services.AddSingleton<IActivitySubmissionReader>(sp => sp.GetRequiredService<InMemoryActivityStore>());
builder.Services.AddSingleton<IIndividualDeadlineReader>(sp => sp.GetRequiredService<InMemoryActivityStore>());
builder.Services.AddSingleton<IOpenActivityCounter, OpenActivityCounter>();

// US-7.4: servis početnog pregleda.
builder.Services.AddScoped<GetHomeOverviewHandler>();

// US-7.10: veze ka otvorenim zadacima i provera ovlašćenja.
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
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, _ => { })
    .AddScheme<AuthenticationSchemeOptions, DemoAuthHandler>(DemoAuthHandler.SchemeName, _ => { });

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
    throw new InvalidOperationException(attachmentPolicy.Error.Message);
}

builder.Services.AddSingleton(attachmentPolicy.Value);

var storageRootPath = attachmentSection.GetValue<string>("StorageRootPath");

if (string.IsNullOrWhiteSpace(storageRootPath))
{
    throw new InvalidOperationException("Nije zadat 'MaterialAttachments:StorageRootPath' (direktorijum za priloge).");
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

builder.Services.AddScoped<CreateUserHandler>();

// ST-031 i ST-032: termini nastave i evidencija prisustva (src/Api/TeachingSessions).
// Skladište (memorija ili JSON) i demo podaci se biraju u sekciji "TeachingSessions" (ADR-0006).
builder.Services.AddTeachingSessionsAndAttendance(builder.Configuration);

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
app.MapControllers();
app.MapEnrollmentEndpoints();

// Javno dostupan demonstracioni endpoint.
app.MapGet("/demo/courses", async (ListCoursesHandler handler, CancellationToken cancellationToken) =>
{
    var courses = await handler.HandleAsync(cancellationToken);
    return Results.Ok(courses);
});

app.MapGet("/courses", async (string? query, SearchCoursesHandler handler, CancellationToken cancellationToken) =>
{
    var courses = await handler.HandleAsync(query, cancellationToken);
    return Results.Ok(courses);
});

app.MapGet("/courses/{id:guid}", async (Guid id, GetCourseHandler handler, CancellationToken cancellationToken) =>
{
    var course = await handler.HandleAsync(id, cancellationToken);

    return course is null
        ? Results.NotFound(new { error = "Predmet ne postoji." })
        : Results.Ok(course);
});

// ST-003: endpoint za izmenu predmeta.
app.MapCourseEndpoints();

// ST-007: endpointi početnog pregleda.
app.MapHomeEndpoints();

// ST-009: endpointi za nastavne materijale i priloge.
app.MapMaterialEndpoints();

// ST-031 i ST-032: endpointi za termine i prisustvo (src/Api/TeachingSessions/TeachingEndpoints.cs).
app.MapTeachingEndpoints();

if (DemoAuthHandler.IsAllowedEnvironment(app.Environment) &&
    app.Configuration.GetValue<bool>("DemoSubmissions"))
{
    var demoSubmission = SubmissionDemoData.CreateSubmission();
    var seeded = demoSubmission.IsSuccess
        ? await app.Services.GetRequiredService<ISubmissionRepository>().AddAsync(demoSubmission.Value)
        : Domain.Results.Result.Failure(demoSubmission.Error);

    if (!seeded.IsSuccess)
    {
        app.Logger.LogError("Demo predaja nije sačuvana ({Code}). {Message}", seeded.Error.Code, seeded.Error.Message);
    }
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
