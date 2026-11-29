using Application.Attendance;
using Application.TeachingSessions;
using Infrastructure.Attendance;
using Infrastructure.TeachingSessions;

namespace Api.TeachingSessions;

/// <summary>
/// Registracija servisa za termine nastave (ST-031) i evidenciju prisustva (ST-032).
/// Skladišta termina i prisustva su memorijska dok se ne odluči o bazi.
/// Izvođenja, grupe i članstvo vode drugi timovi (ST-006, ST-019); do njihove
/// implementacije koriste se memorijske zamene koje su na početku prazne.
/// </summary>
public static class TeachingServiceCollectionExtensions
{
    public static IServiceCollection AddTeachingSessionsAndAttendance(this IServiceCollection services)
    {
        // Konkretne memorijske klase se registruju posebno, da bi testovi mogli da ih popune.
        services.AddSingleton<InMemoryCourseOfferingReader>();
        services.AddSingleton<ICourseOfferingReader>(
            sp => sp.GetRequiredService<InMemoryCourseOfferingReader>());

        services.AddSingleton<InMemorySessionRepository>();
        services.AddSingleton<ISessionRepository>(
            sp => sp.GetRequiredService<InMemorySessionRepository>());

        services.AddSingleton<InMemoryEligibilityProvider>();
        services.AddSingleton<IEligibilityProvider>(
            sp => sp.GetRequiredService<InMemoryEligibilityProvider>());

        services.AddSingleton<InMemoryAttendanceRepository>();
        services.AddSingleton<IAttendanceRepository>(
            sp => sp.GetRequiredService<InMemoryAttendanceRepository>());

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
}
