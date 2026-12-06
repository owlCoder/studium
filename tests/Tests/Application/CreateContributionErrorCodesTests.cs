using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Contributions;
using Domain.Models;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class CreateContributionErrorCodesTests
{
    private const string Fallback = "Evidentiranje doprinosa nije uspelo.";

    [TestCase(CreateContributionErrorCodes.RequestRequired)]
    [TestCase(CreateContributionErrorCodes.NotTeamMember)]
    [TestCase(CreateContributionErrorCodes.PhaseLocked)]
    [TestCase(ContributionErrorCodes.UserRequired)]
    [TestCase(ContributionCreateErrors.TaskRequired)]
    [TestCase(ContributionCreateErrors.AuthorRequired)]
    [TestCase(ContributionCreateErrors.PhaseRequired)]
    [TestCase(ContributionCreateErrors.DescriptionRequired)]
    [TestCase(ContributionCreateErrors.EvidenceEmpty)]
    [TestCase(ContributionCreateErrors.EvidenceLinkAndFile)]
    [TestCase(ContributionCreateErrors.EvidenceInvalidLink)]
    public void MessageFor_SvakiKodImaSopstvenuPoruku(string code)
    {
        Assert.That(CreateContributionErrorCodes.MessageFor(code), Is.Not.EqualTo(Fallback));
    }

    [Test]
    public void MessageFor_NepoznatKod_OpstaPoruka()
    {
        Assert.That(CreateContributionErrorCodes.MessageFor("nesto.nepoznato"), Is.EqualTo(Fallback));
    }
}
