using Application.Academic;
using Application.Access;
using Domain.Academic;
using Domain.Common;
using Infrastructure.Academic;
using NUnit.Framework;

namespace Tests.Academic;

/// <summary>
/// ST-004: pravila za akademske godine (Result umesto izuzetaka).
/// </summary>
[TestFixture]
public sealed class AcademicYearRulesTests
{
    private static readonly UserContext Admin =
        new(Guid.NewGuid(), UserRole.Administrator);

    private InMemoryAcademicYearRepository _years = null!;
    private CreateAcademicYearHandler _create = null!;

    [SetUp]
    public void SetUp()
    {
        _years = new InMemoryAcademicYearRepository();
        _create = new CreateAcademicYearHandler(_years);
    }

    private Task<Result<Guid>> CreateYear(string label, int startYear) =>
        _create.HandleAsync(new CreateAcademicYearCommand(
            Admin,
            label,
            new DateTime(startYear, 10, 1),
            new DateTime(startYear + 1, 9, 30)));

    // ---------- Početak godine mora prethoditi kraju (domen) ----------

    [Test]
    public void Create_StartEqualsEnd_Fails()
    {
        var day = new DateTime(2026, 10, 1);

        var result = AcademicYear.Create(Guid.NewGuid(), "2026/2027", day, day);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
    }

    [Test]
    public void Create_StartOneDayBeforeEnd_Succeeds()
    {
        var result = AcademicYear.Create(
            Guid.NewGuid(), "2026/2027",
            new DateTime(2026, 10, 1), new DateTime(2026, 10, 2));

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void Create_StartAfterEnd_Fails()
    {
        var result = AcademicYear.Create(
            Guid.NewGuid(), "2026/2027",
            new DateTime(2027, 9, 30), new DateTime(2026, 10, 1));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Empty);
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Create_EmptyOrWhitespaceLabel_Fails(string label)
    {
        var result = AcademicYear.Create(
            Guid.NewGuid(), label,
            new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public void Create_EmptyId_Fails()
    {
        var result = AcademicYear.Create(
            Guid.Empty, "2026/2027",
            new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public void Create_TrimsLabel()
    {
        var result = AcademicYear.Create(
            Guid.NewGuid(), "  2026/2027  ",
            new DateTime(2026, 10, 1), new DateTime(2027, 9, 30));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Label, Is.EqualTo("2026/2027"));
    }

    // ---------- Kreiranje godine preko handlera ----------

    [Test]
    public async Task CreateYear_Valid_ReturnsId_AndYearIsStored()
    {
        var result = await CreateYear("2026/2027", 2026);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Not.EqualTo(Guid.Empty));
        Assert.That(await _years.GetByIdAsync(result.Value), Is.Not.Null);
    }

    [Test]
    public async Task CreateYear_StartAfterEnd_Fails_AndNothingIsSaved()
    {
        var result = await _create.HandleAsync(new CreateAcademicYearCommand(
            Admin,
            "2026/2027", new DateTime(2027, 9, 30), new DateTime(2026, 10, 1)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(await _years.ListAsync(), Is.Empty);
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task CreateYear_EmptyLabel_Fails_AndNothingIsSaved(string label)
    {
        var result = await _create.HandleAsync(new CreateAcademicYearCommand(
            Admin,
            label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(await _years.ListAsync(), Is.Empty);
    }

    [TestCase("  2026/2027  ")]
    [TestCase("2026/2027\t")]
    public async Task CreateYear_LabelDiffersOnlyByWhitespace_IsRejectedAsDuplicate(string label)
    {
        await CreateYear("2026/2027", 2026);

        var result = await _create.HandleAsync(new CreateAcademicYearCommand(
            Admin,
            label, new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(await _years.ListAsync(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task CreateYear_LabelDiffersOnlyByCase_IsRejectedAsDuplicate()
    {
        await _create.HandleAsync(new CreateAcademicYearCommand(
            Admin,
            "AY-2026", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));

        var result = await _create.HandleAsync(new CreateAcademicYearCommand(
            Admin,
            "ay-2026", new DateTime(2026, 10, 1), new DateTime(2027, 9, 30)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(await _years.ListAsync(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task CreateYear_TwoDifferentLabels_BothSucceed()
    {
        var first = await CreateYear("2026/2027", 2026);
        var second = await CreateYear("2027/2028", 2027);

        Assert.That(first.IsSuccess, Is.True);
        Assert.That(second.IsSuccess, Is.True);
        Assert.That(first.Value, Is.Not.EqualTo(second.Value));
        Assert.That(await _years.ListAsync(), Has.Count.EqualTo(2));
    }
}

