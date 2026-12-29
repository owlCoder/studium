using Application.Academic;
using Application.Staff;
using Domain.Courses;
using Infrastructure.Persistence;

namespace Api.Academic;

public static class Tim5PersistenceRegistration
{
    public static IServiceCollection AddTim5Persistence(
        this IServiceCollection services,
        SqliteStore store)
    {
        services.AddSingleton(store);

        // ST-004: Akademske godine
        services.AddSingleton<SqliteAcademicYearRepository>();

        services.AddSingleton<IAcademicYearRepository>(sp =>
            sp.GetRequiredService<SqliteAcademicYearRepository>());

        // ST-004: Izvođenja predmeta
        services.AddSingleton<SqliteCourseOfferingRepository>();

        services.AddSingleton<ICourseOfferingRepository>(sp =>
            sp.GetRequiredService<SqliteCourseOfferingRepository>());

        services.AddSingleton<ICourseOfferingLookup>(sp =>
            sp.GetRequiredService<SqliteCourseOfferingRepository>());

        services.AddSingleton<IOfferingStatusReader>(sp =>
            sp.GetRequiredService<SqliteCourseOfferingRepository>());

        services.AddSingleton<IOfferingStateReader>(sp =>
            sp.GetRequiredService<SqliteCourseOfferingRepository>());

        // ST-005: Nastavno osoblje
        services.AddSingleton<SqliteTeachingAssignmentRepository>();

        services.AddSingleton<ITeachingAssignmentRepository>(sp =>
            sp.GetRequiredService<SqliteTeachingAssignmentRepository>());

        return services;
    }
}
