using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Contributions;
using Domain.Models;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class CreateContributionHandlerTests
{
    private static readonly Guid StudentId = ContributionIds.Of(10);
    private static readonly Guid TaskId = ContributionIds.Of(7);
    private static readonly Guid PhaseId = ContributionIds.Of(2);

    private Mock<IContributionWriter> _writer = null!;
    private Mock<ITeamMembershipReader> _membership = null!;
    private Mock<IPhaseLockChecker> _phaseLock = null!;
    private CreateContributionHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _writer = new Mock<IContributionWriter>();
        _membership = new Mock<ITeamMembershipReader>();
        _phaseLock = new Mock<IPhaseLockChecker>();

        // Podrazumevano: student je član tima i faza je otvorena.
        _membership.Setup(m => m.IsTeamMember(StudentId, TaskId)).Returns(true);
        _phaseLock.Setup(p => p.IsLocked(PhaseId)).Returns(false);

        _handler = new CreateContributionHandler(_writer.Object, _membership.Object, _phaseLock.Object);
    }

    private static CreateContributionCommand Command(string description = "Uradio pretragu.",
                                                     params EvidenceInput[] evidence) =>
        new(StudentId, TaskId, PhaseId, description, evidence);

    private void AssertNothingSaved() =>
        _writer.Verify(w => w.Add(It.IsAny<Contribution>()), Times.Never);

    [Test]
    public void Handle_IspravanZahtev_UpisujeDoprinosIVracaId()
    {
        Contribution? saved = null;
        _writer.Setup(w => w.Add(It.IsAny<Contribution>())).Callback<Contribution>(c => saved = c);

        var result = _handler.Handle(Command("Uradio pretragu.",
                                             new EvidenceInput("https://github.com/tim/projekat/pull/1", null)));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(saved, Is.Not.Null);
        Assert.That(result.Value, Is.EqualTo(saved!.Id));
        Assert.That(saved.AuthorId, Is.EqualTo(StudentId));
        Assert.That(saved.CurrentRevision.EvidenceItems.Single().IsLink, Is.True);
        _writer.Verify(w => w.Add(It.IsAny<Contribution>()), Times.Once);
    }

    [Test]
    public void Handle_DokazDatoteka_CuvaSeKaoDatoteka()
    {
        Contribution? saved = null;
        _writer.Setup(w => w.Add(It.IsAny<Contribution>())).Callback<Contribution>(c => saved = c);

        _handler.Handle(Command("Opis", new EvidenceInput(null, "  dokazi/izvestaj.pdf ")));

        var evidence = saved!.CurrentRevision.EvidenceItems.Single();
        Assert.That(evidence.IsLink, Is.False);
        Assert.That(evidence.FilePath, Is.EqualTo("dokazi/izvestaj.pdf"));
    }

    [Test]
    public void Handle_NijeClanTima_NeuspehINistaSeNeUpisuje()
    {
        _membership.Setup(m => m.IsTeamMember(StudentId, TaskId)).Returns(false);

        var result = _handler.Handle(Command());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Value, Is.EqualTo(Guid.Empty));
        Assert.That(result.Error, Is.EqualTo(CreateContributionErrorCodes.NotTeamMember));
        AssertNothingSaved();
    }

    [Test]
    public void Handle_FazaZakljucana_NeuspehINistaSeNeUpisuje()
    {
        _phaseLock.Setup(p => p.IsLocked(PhaseId)).Returns(true);

        var result = _handler.Handle(Command());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CreateContributionErrorCodes.PhaseLocked));
        AssertNothingSaved();
    }

    [Test]
    public void Handle_PrazanAutor_NeuspehPrijavaObavezna()
    {
        var result = _handler.Handle(new CreateContributionCommand(Guid.Empty, TaskId, PhaseId, "Opis",
                                                                   Array.Empty<EvidenceInput>()));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionErrorCodes.UserRequired));
        _membership.Verify(m => m.IsTeamMember(It.IsAny<Guid>(), It.IsAny<Guid>()), Times.Never);
        AssertNothingSaved();
    }

    [Test]
    public void Handle_PrazanOpis_NeuspehINistaSeNeUpisuje()
    {
        var result = _handler.Handle(Command("   "));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionCreateErrors.DescriptionRequired));
        AssertNothingSaved();
    }

    [Test]
    public void Handle_PrazanDokaz_NeuspehINistaSeNeUpisuje()
    {
        var result = _handler.Handle(Command("Opis", new EvidenceInput(null, null)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionCreateErrors.EvidenceEmpty));
        AssertNothingSaved();
    }

    [Test]
    public void Handle_NeispravnaVeza_NeuspehINistaSeNeUpisuje()
    {
        var result = _handler.Handle(Command("Opis", new EvidenceInput("nije-adresa", null)));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionCreateErrors.EvidenceInvalidLink));
        AssertNothingSaved();
    }

    [Test]
    public void Handle_NullZahtev_Neuspeh()
    {
        var result = _handler.Handle(null!);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CreateContributionErrorCodes.RequestRequired));
        AssertNothingSaved();
    }

    [Test]
    public void Handler_ZavisiSamoOdApstrakcija()
    {
        var parameterTypes = typeof(CreateContributionHandler).GetConstructors().Single()
            .GetParameters().Select(parameter => parameter.ParameterType);

        Assert.That(parameterTypes, Has.All.Matches<Type>(type => type.IsInterface));
    }
}

