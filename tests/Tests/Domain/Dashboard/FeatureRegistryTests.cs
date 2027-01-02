using Domain.Dashboard;
using NUnit.Framework;


namespace Tests.Domain.Dashboard;

[TestFixture]
public sealed class FeatureRegistryTests
{
    private static FeatureRegistry CreateRegistry() => new(new[]
    {
        new SupportedActivityType("assignment", FunctionalArea.Assignments, "/offerings/{offeringId}/assignments/{itemId}"),
        new SupportedActivityType("announcement", FunctionalArea.Announcements, "/offerings/{offeringId}/announcements/{itemId}")
    });

    [Test]
    public void IsActivitySupported_VracaTrueZaPodrzanuVrstu()
    {
        Assert.That(CreateRegistry().IsActivitySupported("assignment"), Is.True);
    }

    [Test]
    public void IsActivitySupported_IgnoriseVelikaSlovaIRazmake()
    {
        Assert.That(CreateRegistry().IsActivitySupported("  ASSIGNMENT "), Is.True);
    }

    [TestCase("quiz")]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void IsActivitySupported_VracaFalseZaNepodrzanuIliPraznuVrstu(string? activityType)
    {
        Assert.That(CreateRegistry().IsActivitySupported(activityType), Is.False);
    }

    [Test]
    public void IsAreaAvailable_RazlikujeDostupneINedostupneOblasti()
    {
        var registry = CreateRegistry();

        Assert.Multiple(() =>
        {
            Assert.That(registry.IsAreaAvailable(FunctionalArea.Assignments), Is.True);
            Assert.That(registry.IsAreaAvailable(FunctionalArea.Materials), Is.False);
        });
    }

    [Test]
    public void BuildLink_PodrzanaVrsta_VracaVezu()
    {
        var offeringId = Guid.NewGuid();
        var itemId = Guid.NewGuid();

        var link = CreateRegistry().BuildLink("assignment", offeringId, itemId);

        Assert.Multiple(() =>
        {
            Assert.That(link.IsSuccess, Is.True);
            Assert.That(link.Value, Is.EqualTo($"/offerings/{offeringId}/assignments/{itemId}"));
        });
    }

    [Test]
    public void BuildLink_NepodrzanaVrsta_NemaVezu()
    {
        var link = CreateRegistry().BuildLink("quiz", Guid.NewGuid(), Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(link.IsSuccess, Is.False);
            Assert.That(link.Error, Is.EqualTo(FeatureRegistryErrorCodes.UnsupportedActivityType));
            Assert.That(link.Value, Is.Empty);
        });
    }

    [Test]
    public void BuildLink_PrazanIdentifikator_NemaVezu()
    {
        var link = CreateRegistry().BuildLink("assignment", Guid.Empty, Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(link.IsSuccess, Is.False);
            Assert.That(link.Error, Is.EqualTo(FeatureRegistryErrorCodes.IdentifierRequired));
            Assert.That(link.Value, Is.Empty);
        });
    }

    [Test]
    public void Create_IspravnaLista_VracaUspehIRegistar()
    {
        var result = FeatureRegistry.Create(new[]
        {
            new SupportedActivityType("assignment", FunctionalArea.Assignments, "/offerings/{offeringId}/assignments/{itemId}")
        });

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Error, Is.Empty);
            Assert.That(result.Value is FeatureRegistry registry && registry.IsActivitySupported("assignment"), Is.True);
        });
    }

    [Test]
    public void Create_DuplikatVrste_VracaNeuspehSaKodom()
    {
        var result = FeatureRegistry.Create(new[]
        {
            new SupportedActivityType("assignment", FunctionalArea.Assignments, "/a/{itemId}"),
            new SupportedActivityType("Assignment", FunctionalArea.Assignments, "/b/{itemId}")
        });

        AssertFailure(result, FeatureRegistryErrorCodes.DuplicateActivityType);
    }

    [Test]
    public void Create_PraznaOznaka_VracaNeuspehSaKodom()
    {
        var result = FeatureRegistry.Create(new[]
        {
            new SupportedActivityType(" ", FunctionalArea.Assignments, "/a")
        });

        AssertFailure(result, FeatureRegistryErrorCodes.ActivityCodeRequired);
    }

    [Test]
    public void Create_ApsolutnaIliPraznaVeza_VracaNeuspehSaKodom()
    {
        var absolute = FeatureRegistry.Create(new[]
        {
            new SupportedActivityType("assignment", FunctionalArea.Assignments, "https://x.y")
        });
        var empty = FeatureRegistry.Create(new[]
        {
            new SupportedActivityType("assignment", FunctionalArea.Assignments, "")
        });

        AssertFailure(absolute, FeatureRegistryErrorCodes.InvalidLinkTemplate);
        AssertFailure(empty, FeatureRegistryErrorCodes.InvalidLinkTemplate);
    }

    [Test]
    public void Create_NepoznataOblast_VracaNeuspehSaKodom()
    {
        var result = FeatureRegistry.Create(new[]
        {
            new SupportedActivityType("quiz", (FunctionalArea)99, "/q/{itemId}")
        });

        AssertFailure(result, FeatureRegistryErrorCodes.UnknownFunctionalArea);
    }

    [Test]
    public void Create_NullLista_VracaNeuspehSaKodom()
    {
        AssertFailure(FeatureRegistry.Create(null), FeatureRegistryErrorCodes.ActivityTypesRequired);
    }

    private static void AssertFailure(global::Domain.Common.Result<FeatureRegistry> result, string expectedError)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(expectedError));
            Assert.That(result.Value, Has.Property("SupportedActivityTypes").Empty);
        });
    }
}
