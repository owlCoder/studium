using Application.Academic;
using Application.Access;
using Domain.Academic;
using Infrastructure.Academic;
using Infrastructure.Demo;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004: izmenu akademskih godina i izvođenja sme da radi samo administrator.
/// Za sve ostale uloge zahtev se odbija, a podaci ostaju nepromenjeni.
/// </summary>
[TestFixture]
public sealed class AcademicAuthorizationTests
{
    private static readonly Guid ErsId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static UserContext As(UserRole role) => new(Guid.NewGuid(), role);

    private static CreateAcademicYearCommand NewYear(string label = "2026/2027") =>
        new(label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

    // ---------- AdminGuard ----------

    [Test]
    public void AdminGuard_Administrator_CanManage()
    {
        Assert.That(AdminGuard.CanManage(As(UserRole.Administrator)), Is.True);
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public void AdminGuard_OtherRoles_CannotManage(UserRole role)
    {
        Assert.That(AdminGuard.CanManage(As(role)), Is.False);
    }

    // ---------- Kreiranje akademske godine ----------

    [Test]
    public async Task CreateYear_Administrator_IsAllowed()
    {
        var repo = new InMemoryAcademicYearRepository();
        var handler = new CreateAcademicYearHandler(repo);

        var result = await handler.HandleAsync(As(UserRole.Administrator), NewYear());

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(await repo.ListAsync(), Has.Count.EqualTo(1));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task CreateYear_NonAdmin_IsDenied_AndNothingSaved(UserRole role)
    {
        var repo = new InMemoryAcademicYearRepository();
        var handler = new CreateAcademicYearHandler(repo);

        var result = await handler.HandleAsync(As(role), NewYear());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(AdminGuard.DeniedMessage));
        Assert.That(await repo.ListAsync(), Is.Empty);
    }

    [Test]
    public async Task CreateYear_NonAdmin_IsDenied_EvenWithInvalidData()
    {
        // Provera uloge je pre validacije: neovlašćeni ne dobija poruku o validaciji.
        var repo = new InMemoryAcademicYearRepository();
        var handler = new CreateAcademicYearHandler(repo);

        var result = await handler.HandleAsync(
            As(UserRole.Student),
            new CreateAcademicYearCommand("   ", new DateTime(2030, 1, 1), new DateTime(2029, 1, 1)));

        Assert.That(result.Error, Is.EqualTo(AdminGuard.DeniedMessage));
    }

    // ---------- Izmena akademske godine ----------

    private static async Task<Guid> SeedYear(InMemoryAcademicYearRepository repo)
    {
        var result = await new CreateAcademicYearHandler(repo)
            .HandleAsync(As(UserRole.Administrator), NewYear());
        Assert.That(result.IsSuccess, Is.True, result.Error);
        return result.Value!;
    }

    [Test]
    public async Task UpdateYear_Administrator_IsAllowed()
    {
        var repo = new InMemoryAcademicYearRepository();
        var id = await SeedYear(repo);
        var handler = new UpdateAcademicYearHandler(repo);

        var result = await handler.HandleAsync(
            As(UserRole.Administrator),
            new UpdateAcademicYearCommand(id, "2026/2027 izmenjeno", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That((await repo.GetByIdAsync(id))!.Label, Is.EqualTo("2026/2027 izmenjeno"));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task UpdateYear_NonAdmin_IsDenied_AndYearUnchanged(UserRole role)
    {
        var repo = new InMemoryAcademicYearRepository();
        var id = await SeedYear(repo);
        var handler = new UpdateAcademicYearHandler(repo);

        var result = await handler.HandleAsync(
            As(role),
            new UpdateAcademicYearCommand(id, "Hakovano", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(AdminGuard.DeniedMessage));
        Assert.That((await repo.GetByIdAsync(id))!.Label, Is.EqualTo("2026/2027"));
    }

    // ---------- Kreiranje izvođenja ----------

    private static (CreateCourseOfferingHandler handler, InMemoryCourseOfferingRepository offerings, Guid yearId)
        OfferingSetup()
    {
        var years = new InMemoryAcademicYearRepository();
        var offerings = new InMemoryCourseOfferingRepository();
        var handler = new CreateCourseOfferingHandler(offerings, years, DemoData.CreateCourseReader());
        var yearId = SeedYear(years).GetAwaiter().GetResult();
        return (handler, offerings, yearId);
    }

    [Test]
    public async Task CreateOffering_Administrator_IsAllowed()
    {
        var (handler, offerings, yearId) = OfferingSetup();

        var id = await handler.HandleAsync(
            As(UserRole.Administrator), new CreateCourseOfferingCommand(ErsId, yearId));

        Assert.That(await offerings.GetByIdAsync(id), Is.Not.Null);
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task CreateOffering_NonAdmin_IsDenied_AndNothingSaved(UserRole role)
    {
        var (handler, offerings, yearId) = OfferingSetup();

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.HandleAsync(As(role), new CreateCourseOfferingCommand(ErsId, yearId)));

        Assert.That(await offerings.ExistsAsync(ErsId, yearId), Is.False);
    }

    [Test]
    public void CreateOffering_NonAdmin_IsDenied_BeforeAnyLookup()
    {
        // Neovlašćeni dobija odbijanje, ne "Predmet ne postoji".
        var (handler, _, _) = OfferingSetup();

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.HandleAsync(
                As(UserRole.Student),
                new CreateCourseOfferingCommand(Guid.NewGuid(), Guid.NewGuid())));
    }

    // ---------- Promena stanja izvođenja ----------

    private static async Task<(ChangeOfferingStateHandler handler, InMemoryCourseOfferingRepository repo, CourseOffering offering)>
        StateSetup()
    {
        var repo = new InMemoryCourseOfferingRepository();
        var offering = new CourseOffering(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.That(await repo.TryAddAsync(offering), Is.True);
        return (new ChangeOfferingStateHandler(repo), repo, offering);
    }

    [Test]
    public async Task ChangeState_Administrator_IsAllowed()
    {
        var (handler, repo, offering) = await StateSetup();

        await handler.HandleAsync(
            As(UserRole.Administrator),
            new ChangeOfferingStateCommand(offering.Id, OfferingState.Active));

        Assert.That((await repo.GetByIdAsync(offering.Id))!.State, Is.EqualTo(OfferingState.Active));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task ChangeState_NonAdmin_IsDenied_AndStateUnchanged(UserRole role)
    {
        var (handler, repo, offering) = await StateSetup();

        Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            handler.HandleAsync(
                As(role),
                new ChangeOfferingStateCommand(offering.Id, OfferingState.Active)));

        Assert.That((await repo.GetByIdAsync(offering.Id))!.State, Is.EqualTo(OfferingState.InPreparation));
    }
}
