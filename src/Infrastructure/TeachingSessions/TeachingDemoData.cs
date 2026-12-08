using Domain.Attendance;
using Infrastructure.Attendance;
using Infrastructure.Demo;

namespace Infrastructure.TeachingSessions;

/// <summary>
/// Demo izvođenje, grupe i studenti za termine i prisustvo (ST-031, ST-032), samo za
/// Development. Pravi podaci o izvođenjima, grupama i upisu pripadaju timovima ST-005,
/// ST-019 i ST-006; do tada se kroz API bez ovih podataka ne bi mogao uneti nijedan termin.
/// Identifikatori su stalni, da bi termini sačuvani u JSON fajlu i posle restarta
/// upućivali na isto izvođenje i iste studente (ADR-0006).
/// </summary>
public static class TeachingDemoData
{
    /// <summary>ERS 2026/27, isti identifikator kao u <see cref="DemoData"/>.</summary>
    public static readonly Guid ErsOfferingId = Guid.Parse("33333333-0000-0000-0000-000000000001");

    public static readonly Guid GroupV1 = Guid.Parse("77777777-0000-0000-0000-000000000001");
    public static readonly Guid GroupV2 = Guid.Parse("77777777-0000-0000-0000-000000000002");

    /// <summary>Studenti grupe V1; prvi je demo student iz <see cref="DemoData"/>.</summary>
    public static readonly IReadOnlyList<Guid> V1Students = new[]
    {
        DemoData.DemoStudentId,
        Guid.Parse("aaaaaaaa-0000-0000-0001-000000000001"),
        Guid.Parse("aaaaaaaa-0000-0000-0001-000000000002"),
    };

    /// <summary>Studenti grupe V2.</summary>
    public static readonly IReadOnlyList<Guid> V2Students = new[]
    {
        Guid.Parse("aaaaaaaa-0000-0000-0001-000000000003"),
        Guid.Parse("aaaaaaaa-0000-0000-0001-000000000004"),
    };

    /// <summary>
    /// Student koji 1.12.2026. prelazi iz V1 u V2, da se u demou vidi pravilo podobnosti
    /// u vreme termina (ADR-0005).
    /// </summary>
    public static readonly Guid TransferredStudent = Guid.Parse("aaaaaaaa-0000-0000-0001-000000000005");

    public static readonly DateTime TransferAt = new(2026, 12, 1, 0, 0, 0);

    /// <summary>Izvođenje ERS 2026/27 sa grupama V1 i V2.</summary>
    public static void SeedOfferings(InMemoryCourseOfferingReader offerings)
    {
        ArgumentNullException.ThrowIfNull(offerings);
        offerings.AddGroup(ErsOfferingId, GroupV1).AddGroup(ErsOfferingId, GroupV2);
    }

    /// <summary>Članstva studenata u grupama V1 i V2, uz jedan prelazak iz V1 u V2.</summary>
    public static void SeedEligibility(InMemoryEligibilityProvider eligibility)
    {
        ArgumentNullException.ThrowIfNull(eligibility);

        foreach (var student in V1Students)
            eligibility.Add(ErsOfferingId, GroupV1, student);
        foreach (var student in V2Students)
            eligibility.Add(ErsOfferingId, GroupV2, student);

        eligibility
            .Add(ErsOfferingId, GroupV1, TransferredStudent,
                new MembershipPeriod(DateTime.MinValue, TransferAt))
            .Add(ErsOfferingId, GroupV2, TransferredStudent,
                new MembershipPeriod(TransferAt));
    }
}
