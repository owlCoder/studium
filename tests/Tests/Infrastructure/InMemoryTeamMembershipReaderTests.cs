using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Contributions;
using Domain.Models;
using Infrastructure.Contributions;
using NUnit.Framework;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class InMemoryTeamMembershipReaderTests
{
    [Test]
    public void IsTeamMember_SamoUpisanParJeClan()
    {
        var membership = new InMemoryTeamMembershipReader().AddMember(ContributionIds.Of(10), ContributionIds.Of(7));

        Assert.Multiple(() =>
        {
            Assert.That(membership.IsTeamMember(ContributionIds.Of(10), ContributionIds.Of(7)), Is.True);
            Assert.That(membership.IsTeamMember(ContributionIds.Of(11), ContributionIds.Of(7)), Is.False);
            Assert.That(membership.IsTeamMember(ContributionIds.Of(10), ContributionIds.Of(8)), Is.False);
        });
    }

    [Test]
    public void ForDemo_DemoStudentJeClanZaSvojeZaduzenje_ANijeZaTudje()
    {
        var membership = InMemoryTeamMembershipReader.ForDemo();

        Assert.That(membership.IsTeamMember(DemoContributions.DemoStudentId, DemoContributions.TaskSearchCourses), Is.True);
        Assert.That(membership.IsTeamMember(DemoContributions.DemoStudentId, DemoContributions.TaskEnterTasks), Is.False);
    }

    [Test]
    public void InMemoryContributionReader_KaoWriter_NoviDoprinosSeVidiPriCitanju()
    {
        var store = new InMemoryContributionReader();
        IContributionWriter writer = store;
        var contribution = new Contribution(ContributionIds.Of(7), ContributionIds.Of(10), ContributionIds.Of(2),
                                            "Opis", Array.Empty<Evidence>());

        writer.Add(contribution);

        Assert.That(store.GetById(contribution.Id), Is.SameAs(contribution));
    }
}

