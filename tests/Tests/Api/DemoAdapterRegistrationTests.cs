
using Application;
using Application.Groups;
using Domain.Entities;
using Infrastructure.Demo;
using NUnit.Framework;
using Microsoft.Extensions.DependencyInjection;

namespace Tests.Api;

[TestFixture]
public class DemoAdapterRegistrationTests
{
    [TestCase("Development", true)]
    [TestCase("Testing", true)]
    [TestCase("Production", false)]
    public async Task GroupRepository_UsesDemoGroupsOnlyInAllowedEnvironments(
        string environment, bool demoAllowed)
    {
        using var factory =
            ApiTestHost.CreateWithApplicationAuthentication(environment);

        var repository = factory.Services
            .GetRequiredService<IGroupRepository>();

        var group = await repository.GetByIdAsync(
            DemoData.LecturesGroupId,
            CancellationToken.None);

        Assert.That(group != null, Is.EqualTo(demoAllowed));
    }

    [TestCase("Development", true)]
    [TestCase("Testing", true)]
    [TestCase("Production", false)]
    public async Task StudentLookup_UsesDemoStudentsOnlyInAllowedEnvironments(
        string environment, bool demoAllowed)
    {
        using var factory =
            ApiTestHost.CreateWithApplicationAuthentication(environment);

        var lookup = factory.Services
            .GetRequiredService<IStudentLookup>();

        var isActive = await lookup.IsActiveAsync(
            DemoData.ActiveStudentId,
            CancellationToken.None);

        Assert.That(isActive, Is.EqualTo(demoAllowed));
    }

    [Test]
    public async Task GroupLookup_UsesRegisteredGroupRepository()
    {
        using var factory =
            ApiTestHost.CreateWithApplicationAuthentication("Production");

        var lookup = factory.Services
            .GetRequiredService<IGroupLookup>();

        var exists = await lookup.ExistsAsync(
            DemoData.LecturesGroupId,
            CancellationToken.None);

        Assert.That(exists, Is.False);
    }
}

