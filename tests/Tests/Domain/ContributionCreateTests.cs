using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;
using NUnit.Framework;
using Domain.Enums;

namespace Tests.Domain;

[TestFixture]
public sealed class ContributionCreateTests
{
    private static readonly Guid TaskId = ContributionIds.Of(7);
    private static readonly Guid AuthorId = ContributionIds.Of(10);
    private static readonly Guid PhaseId = ContributionIds.Of(2);

    [Test]
    public void Create_IspravanUnos_PravilnoPodnetDoprinosSaPrvomVerzijom()
    {
        var evidence = new[] { new Evidence { Link = "https://github.com/tim/projekat/pull/3" } };

        var result = Contribution.Create(TaskId, AuthorId, PhaseId, "Uradio pretragu predmeta.", evidence);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Error, Is.Empty);
        var contribution = result.Value!;
        Assert.Multiple(() =>
        {
            Assert.That(contribution.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(contribution.IdTask, Is.EqualTo(TaskId));
            Assert.That(contribution.AuthorId, Is.EqualTo(AuthorId));
            Assert.That(contribution.PhaseId, Is.EqualTo(PhaseId));
            Assert.That(contribution.Status, Is.EqualTo(ContributionStatus.Podnet));
            Assert.That(contribution.Revisions, Has.Count.EqualTo(1));
            Assert.That(contribution.CurrentRevision.RevisionNumber, Is.EqualTo(1));
            Assert.That(contribution.CurrentRevision.AuthorId, Is.EqualTo(AuthorId));
            Assert.That(contribution.CurrentRevision.Description, Is.EqualTo("Uradio pretragu predmeta."));
            Assert.That(contribution.CurrentRevision.EvidenceItems, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void Create_BezDokaza_JeDozvoljeno()
    {
        var result = Contribution.Create(TaskId, AuthorId, PhaseId, "Opis", null);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.CurrentRevision.EvidenceItems, Is.Empty);
    }

    [Test]
    public void Create_OpisSeSkracujeOdRazmaka()
    {
        var result = Contribution.Create(TaskId, AuthorId, PhaseId, "  Opis posla  ", null);

        Assert.That(result.Value!.CurrentRevision.Description, Is.EqualTo("Opis posla"));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Create_PrazanOpis_Neuspeh(string description)
    {
        var result = Contribution.Create(TaskId, AuthorId, PhaseId, description, null);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionCreateErrors.DescriptionRequired));
    }

    [Test]
    public void Create_NullOpis_Neuspeh()
    {
        var result = Contribution.Create(TaskId, AuthorId, PhaseId, null!, null);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionCreateErrors.DescriptionRequired));
    }

    [TestCase(0, 10, 2, ContributionCreateErrors.TaskRequired)]
    [TestCase(7, 0, 2, ContributionCreateErrors.AuthorRequired)]
    [TestCase(7, 10, 0, ContributionCreateErrors.PhaseRequired)]
    public void Create_PrazanId_Neuspeh(int task, int author, int phase, string expectedCode)
    {
        var result = Contribution.Create(ContributionIds.Of(task), ContributionIds.Of(author), ContributionIds.Of(phase),
                                         "Opis", null);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Value, Is.Null);
        Assert.That(result.Error, Is.EqualTo(expectedCode));
    }

    [Test]
    public void Create_JedanNeispravanDokaz_NeuspehSaKodomDokaza()
    {
        var evidence = new[]
        {
            new Evidence { Link = "https://example.com/ok" },
            new Evidence()
        };

        var result = Contribution.Create(TaskId, AuthorId, PhaseId, "Opis", evidence);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionCreateErrors.EvidenceEmpty));
    }

    [Test]
    public void Create_NullDokazUListi_Neuspeh()
    {
        var result = Contribution.Create(TaskId, AuthorId, PhaseId, "Opis", new Evidence[] { null! });

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(ContributionCreateErrors.EvidenceEmpty));
    }
}
