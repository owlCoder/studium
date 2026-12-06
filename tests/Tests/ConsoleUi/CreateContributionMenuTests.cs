using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Contributions;
using ConsoleUi;
using Infrastructure.Contributions;
using Moq;
using NUnit.Framework;

namespace Tests.ConsoleUi;

[TestFixture]
public sealed class CreateContributionMenuTests
{
    private static readonly Guid StudentId = ContributionIds.Of(10);
    private static readonly Guid TaskId = ContributionIds.Of(7);
    private static readonly Guid PhaseId = ContributionIds.Of(2);

    private static (CreateContributionMenu Menu, InMemoryContributionReader Store, StringWriter Output)
        Build(string input, bool phaseLocked = false)
    {
        var store = new InMemoryContributionReader();
        var membership = new InMemoryTeamMembershipReader().AddMember(StudentId, TaskId);
        var phaseLock = new Mock<IPhaseLockChecker>();
        phaseLock.Setup(p => p.IsLocked(It.IsAny<Guid>())).Returns(phaseLocked);

        var handler = new CreateContributionHandler(store, membership, phaseLock.Object);
        var output = new StringWriter();
        return (new CreateContributionMenu(handler, new StringReader(input), output), store, output);
    }

    private static string Lines(params string[] lines) => string.Join(Environment.NewLine, lines);

    [Test]
    public void Run_MarkovPrimer_OpisIVeza_DoprinosJeSacuvan()
    {
        var (menu, store, output) = Build(Lines("Uradio pretragu predmeta.", "https://github.com/tim/projekat/pull/1", ""));

        var result = menu.Run(StudentId, TaskId, PhaseId);

        Assert.That(result.IsSuccess, Is.True);
        var saved = store.GetById(result.Value);
        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.CurrentRevision.EvidenceItems.Single().IsLink, Is.True);
        Assert.That(output.ToString(), Does.Contain("Doprinos je evidentiran"));
    }

    [Test]
    public void Run_PutanjaDoDatoteke_CuvaSeKaoDatoteka()
    {
        var (menu, store, _) = Build(Lines("Napisao testove.", "dokazi/testovi.png", ""));

        var result = menu.Run(StudentId, TaskId, PhaseId);

        Assert.That(store.GetById(result.Value)!.CurrentRevision.EvidenceItems.Single().IsLink, Is.False);
    }

    [Test]
    public void Run_PrazanOpis_PorukaGreskeINistaSeNeCuva()
    {
        var (menu, store, output) = Build(Lines("", ""));

        var result = menu.Run(StudentId, TaskId, PhaseId);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(store.GetAll(), Is.Empty);
        Assert.That(output.ToString(), Does.Contain("Greška: Opis urađenog posla je obavezan."));
    }

    [Test]
    public void Run_FazaZakljucana_PorukaGreskeINistaSeNeCuva()
    {
        var (menu, store, output) = Build(Lines("Opis", ""), phaseLocked: true);

        menu.Run(StudentId, TaskId, PhaseId);

        Assert.That(store.GetAll(), Is.Empty);
        Assert.That(output.ToString(), Does.Contain("zaključana"));
    }

    [Test]
    public void Run_DrugiStudentNijeClanTima_NistaSeNeCuva()
    {
        var (menu, store, output) = Build(Lines("Opis", ""));

        menu.Run(ContributionIds.Of(11), TaskId, PhaseId);

        Assert.That(store.GetAll(), Is.Empty);
        Assert.That(output.ToString(), Does.Contain("Niste član tima"));
    }
}

