using Application.Academic;
using Application.Access;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004 + ST-002: akademsku godinu mogu otvoriti i izmeniti samo administratori.
/// Odbijena operacija ne menja sačuvane podatke.
/// </summary>
[TestFixture]
public sealed class AcademicYearsAuthorizationTests
{
    private InMemoryAcademicYearRepository _repository = null!;
    private CreateAcademicYearHandler _create = null!;
    private UpdateAcademicYearHandler _update = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryAcademicYearRepository();
        _create = new CreateAcademicYearHandler(_repository);
        _update = new UpdateAcademicYearHandler(_repository);
    }

    private static UserContext As(UserRole role) => new(Guid.NewGuid(), role);

    private static CreateAcademicYearCommand CreateAs(UserContext? user, string label = "2026/2027") =>
        new(user!, label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

    private static UpdateAcademicYearCommand UpdateAs(UserContext? user, Guid id) =>
        new(user!, id, "2027/2028", new DateTime(2027, 10, 1), new DateTime(2028, 9, 30));

    private async Task<Guid> CreateYearAsAdmin() =>
        (await _create.HandleAsync(CreateAs(TestUsers.Admin))).Value;

    // ---------- otvaranje godine ----------

    [Test]
    public async Task Create_AsAdministrator_Succeeds()
    {
        var result = await _create.HandleAsync(CreateAs(As(UserRole.Administrator)));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await _repository.ListAsync()).Count, Is.EqualTo(1));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task Create_AsNonAdministrator_IsRejected_AndNothingIsSaved(UserRole role)
    {
        var result = await _create.HandleAsync(CreateAs(As(role)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
        Assert.That(await _repository.ListAsync(), Is.Empty);
    }

    [Test]
    public async Task Create_WithoutLoggedInUser_IsRejected_AndNothingIsSaved()
    {
        var result = await _create.HandleAsync(CreateAs(null));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
        Assert.That(await _repository.ListAsync(), Is.Empty);
    }

    // ---------- izmena godine ----------

    [Test]
    public async Task Update_AsAdministrator_Succeeds()
    {
        var id = await CreateYearAsAdmin();

        var result = await _update.HandleAsync(UpdateAs(As(UserRole.Administrator), id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await _repository.GetByIdAsync(id))!.Label, Is.EqualTo("2027/2028"));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task Update_AsNonAdministrator_IsRejected_AndYearIsUnchanged(UserRole role)
    {
        var id = await CreateYearAsAdmin();

        var result = await _update.HandleAsync(UpdateAs(As(role), id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
        Assert.That((await _repository.GetByIdAsync(id))!.Label, Is.EqualTo("2026/2027"));
    }

    [Test]
    public async Task Update_WithoutLoggedInUser_IsRejected_AndYearIsUnchanged()
    {
        var id = await CreateYearAsAdmin();

        var result = await _update.HandleAsync(UpdateAs(null, id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That((await _repository.GetByIdAsync(id))!.Label, Is.EqualTo("2026/2027"));
    }

    [Test]
    public async Task Create_InvalidUser_IsRejected_AndNothingIsSaved()
    {
        var result = await _create.HandleAsync(CreateAs(new UserContext(Guid.Empty, UserRole.Administrator)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
        Assert.That(await _repository.ListAsync(), Is.Empty);
    }

    [Test]
    public async Task Update_InvalidUser_IsRejected_AndYearIsUnchanged()
    {
        var id = await CreateYearAsAdmin();

        var result = await _update.HandleAsync(UpdateAs(new UserContext(Guid.Empty, UserRole.Administrator), id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
        Assert.That((await _repository.ListAsync()).Single().Label, Is.EqualTo("2026/2027"));
    }

    // ---------- pregled godina ----------

    [Test]
    public async Task List_AsAdministrator_ReturnsYears()
    {
        await CreateYearAsAdmin();

        var result = await new ListAcademicYearsHandler(_repository).HandleAsync(TestUsers.Admin);

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(result.Value, Has.Count.EqualTo(1));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task List_AsNonAdministrator_IsRejected(UserRole role)
    {
        await CreateYearAsAdmin();

        var result = await new ListAcademicYearsHandler(_repository).HandleAsync(As(role));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Samo administrator može pregledati akademske godine."));
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public async Task List_InvalidUser_IsRejected()
    {
        await CreateYearAsAdmin();

        var result = await new ListAcademicYearsHandler(_repository)
            .HandleAsync(new UserContext(Guid.Empty, UserRole.Administrator));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Korisnik nije prijavljen."));
        Assert.That(result.Value, Is.Empty);
    }
}
