using Application.Attendance;
using Application.Engagements;
using Application.TeachingSessions;
using Infrastructure.Attendance;
using Infrastructure.TeachingSessions;

namespace Api.TeachingSessions;

/// <summary>
/// Registracija servisa za termine nastave (ST-031) i evidenciju prisustva (ST-032).
/// Skladišta termina i prisustva su memorijska, osim kada je u podešavanjima zadat
/// <c>TeachingSessions:JsonDataDirectory</c>; tada se čuvaju u JSON fajlovima (ADR-0006).
/// Izvođenja, grupe i članstvo vode drugi timovi (ST-005, ST-006, ST-019); do njihove
/// implementacije koriste se memorijske zamene koje su na početku prazne, osim kada je
/// <c>TeachingSessions:SeedDemoData</c> uključen (samo Development).
/// </summary>
public static class TeachingServiceCollectionExtensions
{
    public const string SectionName = "TeachingSessions";
    public const string SessionsFileName = "termini.json";
    public const string AttendanceFileName = "prisustvo.json";

    public static IServiceCollection AddTeachingSessionsAndAttendance(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        var section = configuration?.GetSection(SectionName);
        var jsonDirectory = section?["JsonDataDirectory"];
        var seedDemoData = section?.GetValue<bool>("SeedDemoData") ?? false;

        // Konkretne memorijske klase se registruju posebno, da bi testovi mogli da ih popune.
        services.AddSingleton(_ => NewDemoAware<InMemoryCourseOfferingReader>(
            seedDemoData, TeachingDemoData.SeedOfferings));
        services.AddSingleton<ICourseOfferingReader>(
            sp => sp.GetRequiredService<InMemoryCourseOfferingReader>());

        services.AddSingleton(_ => NewDemoAware<InMemoryEligibilityProvider>(
            seedDemoData, TeachingDemoData.SeedEligibility));
        services.AddSingleton<IEligibilityProvider>(
            sp => sp.GetRequiredService<InMemoryEligibilityProvider>());

        if (string.IsNullOrWhiteSpace(jsonDirectory))
        {
            services.AddSingleton<InMemorySessionRepository>();
            services.AddSingleton<ISessionRepository>(
                sp => sp.GetRequiredService<InMemorySessionRepository>());

            services.AddSingleton<InMemoryAttendanceRepository>();
            services.AddSingleton<IAttendanceRepository>(
                sp => sp.GetRequiredService<InMemoryAttendanceRepository>());
        }
        else
        {
            services.AddSingleton<ISessionRepository>(
                _ => new JsonSessionRepository(Path.Combine(jsonDirectory, SessionsFileName)));
            services.AddSingleton<IAttendanceRepository>(
                _ => new JsonAttendanceRepository(Path.Combine(jsonDirectory, AttendanceFileName)));
        }

        // Ko predaje na izvođenju: angažovanja iz US-7.2 (ST-007), registrovana u Program.cs.
        services.AddSingleton<ITeachingStaffAccess>(
            sp => new StaffOfferingsTeachingAccess(sp.GetRequiredService<IStaffOfferingsReader>()));

        // Slučajevi upotrebe iz sprinta 3.
        services.AddScoped<CreateSessionHandler>();
        services.AddScoped<SearchSessionsHandler>();
        services.AddScoped<MarkSessionHeldHandler>();
        services.AddScoped<CancelSessionHandler>();
        services.AddScoped<ListEligibleStudentsHandler>();
        services.AddScoped<RecordAttendanceHandler>();

        // Sprint 4: spisak za prisustvo sa brojem unetih i neevidentiranih.
        services.AddScoped<GetAttendanceSheetHandler>();

        return services;
    }

    private static T NewDemoAware<T>(bool seed, Action<T> fill) where T : new()
    {
        var instance = new T();
        if (seed)
            fill(instance);
        return instance;
    }
}
