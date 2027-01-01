using Domain.Enums;
using Domain.Models;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class TeamTaskTest
{
    private static readonly DateTime CreatedAt = new(2026, 11, 12, 22, 0, 0, DateTimeKind.Utc);

    private static TeamTask NewTask(
        string? name = "Testiranje podataka",
        string description = "Opis testiranja") =>
        new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            name,
            description,
            TeamTaskStatus.Planned,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            CreatedAt);

    [Test]
    public void Constructor_ValidData_SetsAllProperties()
    {
        var id = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var phaseId = Guid.NewGuid();
        var responsibleId = Guid.NewGuid();
        var authorId = Guid.NewGuid();

        var task = new TeamTask(id, teamId, "Testiranje podataka", "Opis testiranja",
            TeamTaskStatus.Planned, phaseId, responsibleId, authorId, CreatedAt);

        Assert.Multiple(() =>
        {
            Assert.That(task.Id, Is.EqualTo(id));
            Assert.That(task.TeamID, Is.EqualTo(teamId));
            Assert.That(task.Name, Is.EqualTo("Testiranje podataka"));
            Assert.That(task.Description, Is.EqualTo("Opis testiranja"));
            Assert.That(task.Status, Is.EqualTo(TeamTaskStatus.Planned));
            Assert.That(task.PhaseId, Is.EqualTo(phaseId));
            Assert.That(task.ResponsibleMemberId, Is.EqualTo(responsibleId));
            Assert.That(task.LastChangedBy, Is.EqualTo(authorId));
            Assert.That(task.LastChangedAt, Is.EqualTo(CreatedAt));
        });
    }

    [Test]
    public void Constructor_NameAndDescriptionWithSpaces_AreTrimmed()
    {
        var task = NewTask("  Testiranje podataka  ", "  Opis testiranja  ");

        Assert.Multiple(() =>
        {
            Assert.That(task.Name, Is.EqualTo("Testiranje podataka"));
            Assert.That(task.Description, Is.EqualTo("Opis testiranja"));
        });
    }

    [Test]
    public void Constructor_NullName_DoesNotThrow_NameIsEmpty()
    {
        TeamTask? task = null;

        Assert.That(() => task = NewTask(name: null), Throws.Nothing);
        Assert.That(task!.Name, Is.EqualTo(string.Empty));
    }

    [TestCase("")]
    [TestCase("    ")]
    public void Constructor_BlankName_NameIsEmpty(string name)
    {
        Assert.That(NewTask(name).Name, Is.EqualTo(string.Empty));
    }

    [Test]
    public void Status_IsNotPublicSetter()
    {
        var setter = typeof(TeamTask).GetProperty(nameof(TeamTask.Status))!.SetMethod;

        Assert.That(setter is null || !setter.IsPublic, Is.True);
    }
}
