using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Common;
using Application.Activities;
using Application.Engagements;
using Application.Enrollments;
using Application.Home;
using Domain.Dashboard;
using Domain.Staff;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Home;

[TestFixture]
public sealed class StaffRoleLabelTests
{
    [TestCase("ResponsibleTeacher", "Odgovorni nastavnik")]
    [TestCase("Teacher", "Nastavnik")]
    [TestCase("Assistant", "Asistent")]
    public void For_WhenRoleIsKnown_ReturnsSerbianLabel(string roleName, string expected)
    {
        var label = RoleLabels.For(roleName);


        Assert.That(label, Is.EqualTo(expected));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Dean")]
    public void For_WhenRoleIsUnknownOrEmpty_ReturnsEmptyText(string? roleName)
    {

        var label = RoleLabels.For(roleName);

        Assert.That(label, Is.Empty);
    }

    [Test] // Test iz zadatka US-7.8
    public async Task HomeOverview_WhenUserIsAssistant_ShowsAssistantLabelOnlyInTeachingSection()
    {
        var userId = Guid.NewGuid();
        var bp = Guid.NewGuid();
        var ers = Guid.NewGuid();

        var staff = new Mock<IStaffOfferingsReader>();
        staff.Setup(x => x.ListActiveForUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new TeachingOfferingDto(bp, "Baze podataka", "2026/27", Responsibility.Assistant) });

        var student = new Mock<IStudentOfferingsReader>();
        student.Setup(x => x.ListActiveForStudentAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new EnrolledOfferingDto(ers, "Elementi razvoja softvera", "2026/27") });

        var counter = new Mock<IOpenActivityCounter>();
        counter.Setup(x => x.CountOpenAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                        .ReturnsAsync(Result<int>.Success(0));

        var handler = new GetHomeOverviewHandler(
            new ListMyOfferingsHandler(staff.Object, student.Object),
            counter.Object,
            new FeatureRegistry(Array.Empty<SupportedActivityType>()));

        var result = (await handler.HandleAsync(userId)).Value is HomeOverviewDto value ? value : new HomeOverviewDto();

        Assert.Multiple(() =>
        {
            Assert.That(result.Teaching.Single().RoleLabel, Is.EqualTo("Asistent"));
            Assert.That(result.Enrolled.Single().RoleLabel, Is.Empty);
        });

    }
}
