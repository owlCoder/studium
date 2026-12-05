using Application.Academic;
using Application.Access;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004 + ST-002: akademske godine može da kreira i menja samo administrator.
/// Za sve ostale uloge zahtev se odbija, a podaci ostaju nepromenjeni.
/// </summary>
[TestFixture]
public sealed class AcademicYearAuthorizationTests
{
    private const string DeniedCreate = "Samo administrator može kreirati akademsku godinu.";
    private const string DeniedUpdate = "Samo administrator može menjati akademsku godinu.";
    private const string NotLoggedIn = "Korisnik nije prijavljen.";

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

    private static CreateAcademicYearCommand CreateAs(UserContext user, string label = "2026/2027") =>
        new(user, label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

    private static UpdateAcademicYearCommand UpdateAs(UserContext user, Guid id, string label) =>
        new(user, id, label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

    private async Task<Guid> SeedYearAsync()
    {
        var result = await _create.HandleAsync(CreateAs(As(UserRole.Administrator)));
        Assert.That(result.IsSuccess, Is.True, result.Error);
        return result.Value;
    }

    // ---------- Kreiranje ----------

    [Test]
    public async Task CreateYear_Administrator_IsAllowed()
    {
        var result = await _create.HandleAsync(CreateAs(As(UserRole.Administrator)));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That(await _repository.ListAsync(), Has.Count.EqualTo(1));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task CreateYear_NonAdministrator_IsRejected_AndNothingIsSaved(UserRole role)
    {
        var result = await _create.HandleAsync(CreateAs(As(role)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(DeniedCreate));
        Assert.That(await _repository.ListAsync(), Is.Empty);
    }

    [Test]
    public async Task CreateYear_NotLoggedIn_IsRejected_AndNothingIsSaved()
    {
        var result = await _create.HandleAsync(CreateAs(null!));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(NotLoggedIn));
        Assert.That(await _repository.ListAsync(), Is.Empty);
    }

    [Test]
    public async Task CreateYear_NonAdministrator_IsRejected_BeforeValidation()
    {
        // Provera uloge je pre validacije: neovlašćeni ne dobija poruku o validaciji.
        var result = await _create.HandleAsync(CreateAs(As(UserRole.Student), "   "));

        Assert.That(result.Error, Is.EqualTo(DeniedCreate));
    }

    // ---------- Izmena ----------

    [Test]
    public async Task UpdateYear_Administrator_IsAllowed()
    {
        var id = await SeedYearAsync();

        var result = await _update.HandleAsync(
            UpdateAs(As(UserRole.Administrator), id, "2026/2027 izmenjeno"));

        Assert.That(result.IsSuccess, Is.True, result.Error);
        Assert.That((await _repository.GetByIdAsync(id))!.Label, Is.EqualTo("2026/2027 izmenjeno"));
    }

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Teacher)]
    [TestCase(UserRole.Assistant)]
    public async Task UpdateYear_NonAdministrator_IsRejected_AndYearUnchanged(UserRole role)
    {
        var id = await SeedYearAsync();

        var result = await _update.HandleAsync(UpdateAs(As(role), id, "Promenjeno"));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(DeniedUpdate));
        Assert.That((await _repository.GetByIdAsync(id))!.Label, Is.EqualTo("2026/2027"));
    }

    [Test]
    public async Task UpdateYear_NotLoggedIn_IsRejected_AndYearUnchanged()
    {
        var id = await SeedYearAsync();

        var result = await _update.HandleAsync(UpdateAs(null!, id, "Promenjeno"));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(NotLoggedIn));
        Assert.That((await _repository.GetByIdAsync(id))!.Label, Is.EqualTo("2026/2027"));
    }

    [Test]
    public async Task UpdateYear_NonAdministrator_IsRejected_EvenForUnknownYear()
    {
        // Neovlašćeni ne sme da sazna da li godina postoji.
        var result = await _update.HandleAsync(UpdateAs(As(UserRole.Student), Guid.NewGuid(), "X"));

        Assert.That(result.Error, Is.EqualTo(DeniedUpdate));
    }
}
