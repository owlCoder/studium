
using Api.Users;
using System.Security.Claims;
using Api.Home;
using Api.Assignments;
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
using Infrastructure.Enrollments;
using Infrastructure.Engagements;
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
using Infrastructure.Access;
using Infrastructure.Search;

// ST-006: upis studenta na izvođenje
using Application.CourseEnrollments;
using Infrastructure.CourseEnrollments;
using Api.CourseEnrollments;

using Application.Submissions;
using Infrastructure.Submissions;
using Api.Submissions;
using Api.Academic;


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
builder.Services.AddScoped<SearchCoursesHandler>();
builder.Services.AddScoped<GetCourseHandler>();
// Users: status i deaktivacija (Stefan)
builder.Services.AddScoped<DeactivateUserHandler>();

// ST-003: izmena postojećeg predmeta.
builder.Services.AddSingleton<
    ICourseManagementRepository,
    InMemoryCourseManagementRepository>();

builder.Services.AddScoped<UpdateCourseHandler>();

// Koristi se postojeća provera aktivnih izvođenja.
builder.Services.AddSingleton<
    Infrastructure.Academic.InMemoryCourseOfferingRepository>();

builder.Services.AddSingleton<Domain.Courses.ICourseOfferingLookup>(sp =>
    sp.GetRequiredService<
        Infrastructure.Academic.InMemoryCourseOfferingRepository>());


// ST-004 → ST-007: stanje i arhiviranost izvođenja iz iste evidencije izvođenja.
builder.Services.AddSingleton<Application.Academic.IOfferingStatusReader>(sp =>
    sp.GetRequiredService<
        Infrastructure.Academic.InMemoryCourseOfferingRepository>());


// ST-004: veb ulaz za stanje izvođenja (GET /offerings/statuses, samo administrator).
builder.Services.AddScoped<Application.Academic.GetOfferingStatusesHandler>();

// ST-005: nastavno osoblje se bira iz stvarnih korisničkih naloga (ST-001).
builder.Services.AddSingleton<Application.Staff.IUserDirectory, Infrastructure.Staff.UserAccountDirectory>();

// Iz main (ST-006): upisi i pristup izvođenju preko kontrolera.
builder.Services.AddControllers();
// ST-006: jedna evidencija članstva za upis, pretragu i prekid (bez nezavisnih kopija).
builder.Services.AddSingleton(_ => new InMemoryCourseEnrollmentRepository(DemoData.CreateEnrollments()));
builder.Services.AddSingleton<IEnrollmentRepository>(sp => sp.GetRequiredService<InMemoryCourseEnrollmentRepository>());
builder.Services.AddSingleton<ICourseEnrollmentRepository>(sp => sp.GetRequiredService<InMemoryCourseEnrollmentRepository>());
builder.Services.AddSingleton<IOfferingAccessReader>(_ => DemoData.CreateOfferingAccessReader());
builder.Services.AddScoped<EnrollmentService>();
builder.Services.AddScoped<EnrollStudentHandler>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<InMemoryAssignmentDraftWriter>();
builder.Services.AddSingleton<IAssignmentDraftWriter>(
    services => services.GetRequiredService<InMemoryAssignmentDraftWriter>());
builder.Services.AddSingleton<IAssignmentRepository>(
    services => services.GetRequiredService<InMemoryAssignmentDraftWriter>());
// Potpis porta odgovara postojećoj grani feature/st-011-us-08.
builder.Services.AddSingleton<IStudentAssignmentReader>(
    services => services.GetRequiredService<InMemoryAssignmentDraftWriter>());
builder.Services.AddScoped<GetStudentAssignmentsHandler>();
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
builder.Services.AddSingleton<IAssignmentDraftEditor>(
    services => services.GetRequiredService<InMemoryAssignmentDraftWriter>());
builder.Services.AddScoped<AssignmentDraftAccess>(services =>
{
    var user = services.GetRequiredService<IHttpContextAccessor>().HttpContext?.User;
    Guid? userId = user?.Identity?.IsAuthenticated == true &&
        Guid.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
    return new AssignmentDraftAccess(userId, services.GetRequiredService<IStaffOfferingsReader>(),
        services.GetRequiredService<IAssignmentCreationAccess>());
});
builder.Services.AddScoped<AssignmentDraftHandler>(services => new AssignmentDraftHandler(
    services.GetRequiredService<IAssignmentRepository>(),
    services.GetRequiredService<AssignmentDraftAccess>(),
    services.GetRequiredService<IAssignmentDraftEditor>()));

// ST-018 KT2 (US-09, US-10, US-11): pravila pristupa sadržaju za pretragu i obaveštenja.
// Članstva se čitaju iz stvarnih upisa i pristupa izvođenju (gore), ne iz test podataka.
builder.Services.AddSingleton<IMembershipReader, EnrollmentMembershipReader>();
builder.Services.AddSingleton<IContentAccessPolicy, ContentAccessPolicy>();

// ST-018 KT2 (US-16): pretraga sadržaja preko svih izvora (izvođenja, zadaci, materijali, obaveštenja).
// Do baze i integracije ST-008/ST-009/ST-011 zadaci, materijali i obaveštenja su demo podaci u memoriji.
builder.Services.AddSingleton<IAssignmentListReader>(_ => new InMemoryAssignmentListReader(SearchDemoCatalog.CreateAssignments()));
builder.Services.AddSingleton<ISearchableContentSource, OfferingSearchSource>();
builder.Services.AddSingleton<ISearchableContentSource, AssignmentSearchSource>();
builder.Services.AddSingleton<ISearchableContentSource>(_ => new InMemoryMaterialSearchSource(SearchDemoCatalog.CreateMaterials()));
builder.Services.AddSingleton<ISearchableContentSource>(_ => SearchDemoData.CreateAnnouncementSource());
// Uloge dok se ne integriše ST-001/ST-002: demo nastavnik ERS-a je nastavnik, svi ostali su studenti.
builder.Services.AddSingleton<IUserRoleReader>(_ => new InMemoryUserRoleReader(new[] { (DemoData.ErsTeacherId, UserRole.Teacher) }));
builder.Services.AddScoped<SearchContentHandler>();

// US-7.6: registar podržanih funkcija (ST-007); neispravna konfiguracija zaustavlja pokretanje.
var featureRegistry = SupportedFeatures.CreateRegistry();
if (!featureRegistry.IsSuccess)
{
    Console.Error.WriteLine($"Registar podržanih funkcija nije ispravan: {featureRegistry.Error}");
    Environment.ExitCode = 1;
    return;
}
builder.Services.AddSingleton(featureRegistry.Value is FeatureRegistry registry ? registry : new FeatureRegistry(Array.Empty<SupportedActivityType>()));
builder.Services.AddScoped<FilterSupportedActivitiesHandler>();
// US-7.1: izvođenja na koja je student upisan, trajno u JSON fajlu.
// Migracija: ako fajla nema, pravi se odmah pri pokretanju sa početnim podacima.
var studentOfferingsFile = builder.Configuration["StudentOfferings:JsonFilePath"] is string offeringsPath ? offeringsPath : "App_Data/st-007/izvodjenja.json";
StudentOfferingsJsonFile.EnsureCreated(studentOfferingsFile, DemoData.CreateStudentOfferingsData());
// ST-004 → US-7.1: arhivirana izvođenja se ne prikazuju (IOfferingStatusReader registrovan gore).
builder.Services.AddSingleton<IStudentOfferingsReader>(sp => new NonArchivedStudentOfferingsReader(
    new JsonStudentOfferingsReader(studentOfferingsFile),
    sp.GetRequiredService<Application.Academic.IOfferingStatusReader>()));
builder.Services.AddScoped<ListStudentOfferingsHandler>();

// US-7.2: izvođenja na kojima je korisnik angažovan, uz listu upisa iz US-7.1
// Angažovanja su trajno u JSON fajlu; ako fajla nema, pravi se pri pokretanju sa početnim podacima.
var staffOfferingsFile = builder.Configuration["StaffOfferings:JsonFilePath"] is string staffPath ? staffPath : "App_Data/st-007/angazovanja.json";
StaffOfferingsJsonFile.EnsureCreated(staffOfferingsFile, DemoData.CreateStaffOfferingsData());
builder.Services.AddSingleton<IStaffOfferingsReader>(_ => new JsonStaffOfferingsReader(staffOfferingsFile));
builder.Services.AddScoped<IMyOfferingsQuery, ListMyOfferingsHandler>();

// US-7.3: pravo pravilo otvorene aktivnosti
builder.Services.AddSingleton(TimeProvider.System);
// US-7.3, US-7.9: aktivnosti, predaje i pojedinačni rokovi trajno u JSON fajlu.
// Migracija: ako fajla nema, pravi se odmah pri pokretanju (prazne tabele; zadaci i predaje dolaze iz ST-011 i ST-012).
var activitiesFile = builder.Configuration["Activities:JsonFilePath"] is string activitiesPath ? activitiesPath : "App_Data/st-007/aktivnosti.json";
ActivitiesJsonFile.EnsureCreated(activitiesFile, new ActivitiesJsonFile.Content());
builder.Services.AddSingleton(new JsonActivityStore(activitiesFile));
builder.Services.AddSingleton<IActivityReader>(sp => new AssignmentActivityReader(
    sp.GetRequiredService<IStudentAssignmentReader>(), sp.GetRequiredService<JsonActivityStore>()));
builder.Services.AddSingleton<IActivitySubmissionReader>(sp => new AssignmentActivitySubmissionReader(
    sp.GetRequiredService<IStudentAssignmentReader>(), sp.GetRequiredService<ISubmissionRepository>(),
    sp.GetRequiredService<JsonActivityStore>(), sp.GetRequiredService<JsonActivityStore>()));
// US-7.9: pojedinačni rokovi (ST-015); kad ST-015 uđe u main, ovde ide adapter nad njihovim IRokoviRepository.
builder.Services.AddSingleton<IIndividualDeadlineReader>(sp => sp.GetRequiredService<JsonActivityStore>());
builder.Services.AddSingleton<IOpenActivityCounter, OpenActivityCounter>();

// US-7.4: servis početnog pregleda (spaja US-7.1, US-7.2 i US-7.3; veze prema US-7.6)
builder.Services.AddScoped<GetHomeOverviewHandler>();

// US-7.10: veze ka svakom otvorenom zadatku i provera ovlašćenja pri otvaranju veze
builder.Services.AddSingleton<IOpenTaskLinkReader, OpenTaskLinkReader>();
builder.Services.AddScoped<CheckContentAccessHandler>();

// US-7.5: identitet iz sesije; sesije i stanje naloga trajno u JSON fajlu..
var identityFile = builder.Configuration["Identity:JsonFilePath"] is string identityPath ? identityPath : "App_Data/st-007/identitet.json";
builder.Services.AddSingleton(new JsonSessionReader(identityFile, TimeProvider.System)); builder.Services.AddSingleton<ISessionReader>(sp => sp.GetRequiredService<JsonSessionReader>());
builder.Services.AddSingleton<JsonAccountStatusReader>(sp =>
    new JsonAccountStatusReader(
        identityFile, sp.GetRequiredService<IUserRepository>()));

builder.Services.AddSingleton<IAccountStatusReader>(sp =>
    sp.GetRequiredService<JsonAccountStatusReader>());
builder.Services.AddScoped<ResolveSessionUserHandler>();

// Integracija ST-007 i main: u aplikaciji postoje dve prijave.
//  - StudiumSession (US-7.5): token sesije u zaglavlju "Authorization: Bearer ...";
//  - Demo (main, drugi tim): zaglavlje X-Demo-UserId, samo u Development/KT1.
// Podrazumevana šema samo prosleđuje zahtev: sa Bearer tokenom ide na sesiju, inače na Demo.
// Tako [Authorize] kontroleri drugog tima rade kao i pre, a ST-007 endpointi traže
// politiku "StudiumSessionOnly", pa za njih važi SAMO sesija (ID se nikad ne uzima iz zahteva).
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


// ST-017 (tim 6): obaveštenja trajno u JSON fajlu (ADR-0008, zahtev 4.1); jedno skladište za čitanje i upis.
// Testovi zadaju svoj fajl preko Notifications:JsonFilePath.
var notificationsFile = builder.Configuration["Notifications:JsonFilePath"] is string notificationsPath && notificationsPath.Length > 0
    ? notificationsPath
    : "App_Data/st-017/obavestenja.json";

// Seed (zahtev 4.1): demo obaveštenja se upisuju samo ako fajla još nema; postojeći fajl se ne dira.
var notificationsSeed = Infrastructure.Notifications.NotificationsJsonFile.EnsureCreated(
    notificationsFile, Infrastructure.Notifications.DemoNotifications.Create());
if (notificationsSeed.IsFailure)
    Console.WriteLine($"ST-017: početna obaveštenja nisu upisana: {notificationsSeed.Error}");

builder.Services.AddSingleton(new Infrastructure.Notifications.JsonNotificationRepository(notificationsFile));
builder.Services.AddSingleton<Application.Notifications.INotificationReader>(sp =>
    sp.GetRequiredService<Infrastructure.Notifications.JsonNotificationRepository>());
builder.Services.AddSingleton<Application.Notifications.INotificationWriter>(sp =>
    sp.GetRequiredService<Infrastructure.Notifications.JsonNotificationRepository>());
// ST-017 (zahtevi 4.1 i 4.3): status skladišta, da se "nema obaveštenja" razlikuje od "skladište ne radi".
builder.Services.AddSingleton<Application.Notifications.INotificationStoreStatus>(sp =>
    sp.GetRequiredService<Infrastructure.Notifications.JsonNotificationRepository>());
// ST-017 US-08: obaveštenja pri objavi zadatka (ST-011 poziva IAssignmentPublishedListener).
builder.Services.AddScoped<Application.Notifications.INotificationRecorder, Application.Notifications.RecordNotificationHandler>();
builder.Services.AddScoped<Application.Notifications.INotificationRecipientReader, Infrastructure.Notifications.EnrollmentNotificationRecipientReader>();
builder.Services.AddScoped<Application.Notifications.AssignmentPublishedNotifier>();
builder.Services.AddScoped<Application.Assignments.IAssignmentPublishedListener>(sp =>
    sp.GetRequiredService<Application.Notifications.AssignmentPublishedNotifier>());
builder.Services.AddScoped<Application.Notifications.ListMyNotificationsHandler>();
builder.Services.AddScoped<Application.Notifications.MarkNotificationReadHandler>();
// ST-017 KT2 (US-07, US-08): otvaranje obaveštenja i razlog kad izvor nije dostupan.
// Stanje izvora je u memoriji dok se ne poveže sa materijalima i zadacima (ST-009, ST-011).
builder.Services.AddSingleton<Infrastructure.Notifications.InMemorySourceStateReader>();
// ST-017 US-04: stanje zadatka čita se iz pravih zadataka (ST-011); ostali izvori iz memorije.
builder.Services.AddSingleton<Application.Notifications.ISourceStateReader>(sp =>
    new Infrastructure.Notifications.AssignmentSourceStateReader(
        sp.GetRequiredService<IAssignmentRepository>(),
        sp.GetRequiredService<Infrastructure.Notifications.InMemorySourceStateReader>()));
builder.Services.AddScoped<Application.Notifications.OpenNotificationHandler>();

// ST-009: memorijsko skladište materijala do odluke o bazi (ADR).
builder.Services.AddSingleton<IMaterialRepository, InMemoryMaterialRepository>();
builder.Services.AddScoped<CreateMaterialHandler>();
// ST-005 još nije integrisan: privremeni adapter bez angažovanja odbija sve (403).
builder.Services.AddSingleton<IOfferingStaffChecker>(_ => new InMemoryOfferingStaffChecker());

// ST-010 (US-01): fascikle materijala; memorijsko skladište do odluke o bazi (ADR).
// Pravo proverava isti IOfferingStaffChecker kao ST-009.
builder.Services.AddSingleton<IMaterialFolderRepository, InMemoryMaterialFolderRepository>();
builder.Services.AddScoped<CreateMaterialFolderHandler>();
builder.Services.AddScoped<RenameMaterialFolderHandler>();
builder.Services.AddScoped<MoveMaterialToFolderHandler>();
builder.Services.AddScoped<GetMaterialStructureForStaffHandler>();

// ST-009 (US-10): lista objavljenih materijala za upisanog studenta (ST-006).
// Članstvo proverava IMembershipReader registrovan gore za ST-018 (EnrollmentMembershipReader,
// stvarni upisi iz ST-006); ST-009 ne registruje sopstveni adapter za taj port.
builder.Services.AddScoped<ListPublishedMaterialsForStudentHandler>();

// ST-009 (US-05): dozvoljeni tipovi i maksimalna veličina priloga iz konfiguracije.
// Nedostajuća ili neispravna konfiguracija zaustavlja pokretanje umesto da prihvati sve.
// Pokretanje se zaustavlja bez izuzetka (ADR-0005), istim obrascem kao registar funkcija (US-7.6).
var attachmentSection = builder.Configuration.GetSection("MaterialAttachments");
var attachmentPolicy = AttachmentUploadPolicy.Create(
    attachmentSection.GetSection("AllowedExtensions").Get<string[]>(),
    attachmentSection.GetValue<long>("MaxSizeInBytes"));
if (attachmentPolicy.IsFailure)
{
    Console.Error.WriteLine($"Podešavanja priloga nisu ispravna: {attachmentPolicy.Error.Message}");
    Environment.ExitCode = 1;
    return;
}
builder.Services.AddSingleton(attachmentPolicy.Value);

// ST-009 (US-04): skladište sadržaja priloga na disku (ADR-0001) i podaci o prilozima.
// Relativna putanja se računa od korena aplikacije; bez konfiguracije pokretanje se zaustavlja.
var storageRootPath = attachmentSection.GetValue<string>("StorageRootPath");
if (string.IsNullOrWhiteSpace(storageRootPath))
{
    Console.Error.WriteLine("Nije zadat 'MaterialAttachments:StorageRootPath' (direktorijum za priloge).");
    Environment.ExitCode = 1;
    return;
}
builder.Services.AddSingleton<IAttachmentFileStorage>(new LocalDiskAttachmentFileStorage(
    Path.Combine(builder.Environment.ContentRootPath, storageRootPath)));
builder.Services.AddSingleton<IMaterialAttachmentRepository, InMemoryMaterialAttachmentRepository>();
builder.Services.AddScoped<AttachFileToMaterialHandler>();
builder.Services.AddScoped<UploadMaterialAttachmentsHandler>();
builder.Services.AddScoped<RemoveMaterialAttachmentHandler>();

// ST-009 (zaštita pristupa, tačka 1): preuzimanje priloga uz proveru članstva.
// Koristi IMembershipReader registrovan gore za ST-018 (EnrollmentMembershipReader).
builder.Services.AddScoped<DownloadMaterialAttachmentHandler>();

// ST-009 (US-03): memorijsko skladište spoljnih veza materijala do odluke o bazi (ADR-0003).
// HTTP endpoint za dodavanje veze još nije dodat.
builder.Services.AddSingleton<IMaterialExternalLinkRepository, InMemoryMaterialExternalLinkRepository>();
builder.Services.AddScoped<AddMaterialExternalLinkHandler>();
builder.Services.AddScoped<RemoveMaterialExternalLinkHandler>();

// ST-014 (KT1 + KT2): čuvanje, izmena, objava i uvid u pregled rada. Pravo pristupa se proverava
// nad predajom iz ST-013 portova (predaja → zadatak → izvođenje → angažovanje).
builder.Services.AddSingleton<Application.Reviews.IReviewRepository, Infrastructure.Reviews.InMemoryReviewRepository>();
builder.Services.AddScoped<Application.Reviews.ReviewAccessGuard>();
builder.Services.AddScoped<Application.Reviews.SaveReviewDraftHandler>();
builder.Services.AddScoped<Application.Reviews.PublishReviewHandler>();
builder.Services.AddScoped<Application.Reviews.GetPublishedReviewHandler>();

builder.Services.AddSingleton<ISubmissionRepository, InMemorySubmissionRepository>();
builder.Services.AddScoped<ICurrentUser, HttpCurrentStudent>();
builder.Services.AddScoped<GetOwnSubmissionHandler>();
builder.Services.AddSingleton<IAssignmentReader, SubmissionAssignmentReader>();
builder.Services.AddSingleton<IEnrollmentChecker, AssignmentEnrollmentChecker>();
builder.Services.AddSingleton<IClock, SubmissionClock>();
builder.Services.AddScoped<SubmitWorkHandler>(services => new SubmitWorkHandler(
    services.GetRequiredService<ICurrentUser>(),
    services.GetRequiredService<IClock>(),
    services.GetRequiredService<IAssignmentReader>(),
    services.GetRequiredService<IEnrollmentChecker>(),
    services.GetRequiredService<ISubmissionRepository>()));

// ST-013 (tim 8): pregled pristiglih radova. Zadaci, članstvo, predaje i stanja pregleda su
// privremeno u jednom memorijskom skladištu (portovi u Application/Submissions/SubmissionReviewPorts.cs);
// pravo pristupa se čita iz evidencije angažovanja (ST-005, US-7.2), ne iz sopstvene liste.
builder.Services.AddSingleton<InMemorySubmissionReviewStore>();
builder.Services.AddSingleton<IReviewTaskReader>(sp => sp.GetRequiredService<InMemorySubmissionReviewStore>());
builder.Services.AddSingleton<IOfferingStudentReader>(sp => sp.GetRequiredService<InMemorySubmissionReviewStore>());
builder.Services.AddSingleton<ISubmittedWorkReader>(sp => sp.GetRequiredService<InMemorySubmissionReviewStore>());
// Stanje pregleda daje ST-014 (objavljeni pregledi); demo stanja iz skladišta važe dok pregled ne postoji.
builder.Services.AddSingleton<IReviewStatusReader>(sp => new Infrastructure.Reviews.PublishedReviewStatusReader(
    sp.GetRequiredService<Application.Reviews.IReviewRepository>(),
    sp.GetRequiredService<InMemorySubmissionReviewStore>()));
builder.Services.AddSingleton<IStaffAccessChecker, EngagementStaffAccessChecker>();
builder.Services.AddScoped<Application.ISubmissionOverviewService, SubmissionOverviewService>();

builder.Services.AddScoped<CreateUserHandler>();

builder.Services.AddScoped<SetUserEmailHandler>();
builder.Services.AddScoped<ConfirmUserEmailHandler>();
// ST-001: aktivacija naloga kodom
builder.Services.AddSingleton<IActivationCodeRepository, InMemoryActivationCodeRepository>();
builder.Services.AddScoped<IssueActivationCodeHandler>();
builder.Services.AddScoped<ActivateWithCodeHandler>();

// ST-031 i ST-032: termini nastave i evidencija prisustva (src/Api/TeachingSessions).
// Skladište (memorija ili JSON) i demo podaci se biraju u sekciji "TeachingSessions" (ADR-0006).
builder.Services.AddTeachingSessionsAndAttendance(builder.Configuration);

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
        app.Services.GetRequiredService<JsonSessionReader>(),
        app.Services.GetRequiredService<JsonAccountStatusReader>());
    app.Logger.LogInformation("Demo token sesije studenta (samo Development): {DemoToken}", demoToken);


    // US-7.8: demo nastavnik i asistentkinja, da se vidi sekcija „Predajem” sa oznakom uloge.
    var sessions = app.Services.GetRequiredService<JsonSessionReader>();
    var accounts = app.Services.GetRequiredService<JsonAccountStatusReader>();
    app.Logger.LogInformation("Demo token sesije nastavnika (samo Development): {DemoToken}",
        DemoSession.StartForDemoTeacher(sessions, accounts));
    app.Logger.LogInformation("Demo token sesije asistentkinje (samo Development): {DemoToken}",
        DemoSession.StartForDemoAssistant(sessions, accounts));

    // ST-013 (tim 8): demo zadatak na ERS (10 studenata, 7 predaja, 4 pregledane) za demo nastavnika.
    SubmissionReviewDemo.Seed(
        app.Services.GetRequiredService<InMemorySubmissionReviewStore>(),
        DemoActivities.ErsOfferingId);

    // US-7.10: demo zadaci na ERS (jedan objavljen, jedan nacrt), da se vide veze ka zadacima.
    var seededAssignments = await DemoActivities.SeedAssignmentsAsync(
        app.Services.GetRequiredService<IAssignmentRepository>(),
        app.Services.GetRequiredService<TimeProvider>());
    if (!seededAssignments.IsSuccess)
    {
        app.Logger.LogError("Demo zadaci nisu pripremljeni ({Code}). {Message}",
            seededAssignments.Error.Code, seededAssignments.Error.Message);
        Environment.ExitCode = 1;
        return;
    }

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


// ST-003: endpointi pretrage i prikaza predmeta su u src/Api/Courses/CourseEndpoints.cs.
app.MapCourseEndpoints();
app.MapOfferingStatusEndpoints();

// ST-007: endpointi početnog pregleda (US-7.1, 7.2, 7.4, 7.5, 7.6, 7.10) su u src/Api/Home/HomeEndpoints.cs.
app.MapHomeEndpoints();
app.MapStudentAssignmentEndpoints();


// ST-009: endpointi za nastavne materijale i priloge (src/Api/Materials/MaterialEndpoints.cs).
app.MapMaterialEndpoints();

// ST-010: endpointi za fascikle materijala (src/Api/Materials/MaterialFolderEndpoints.cs).
app.MapMaterialFolderEndpoints();

// ST-014: endpointi za pregled rada (src/Api/Reviews/ReviewEndpoints.cs).
app.MapReviewEndpoints();

// ST-031 i ST-032: endpointi za termine i prisustvo (src/Api/TeachingSessions/TeachingEndpoints.cs).
app.MapTeachingEndpoints();

// ST-013 (tim 8): pregled pristiglih radova (src/Api/Submissions/SubmissionReviewEndpoints.cs).
app.MapSubmissionReviewEndpoints();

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
