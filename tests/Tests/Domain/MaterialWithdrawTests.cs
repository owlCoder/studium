using Domain.Materials;
using NUnit.Framework;

namespace Tests.Domain;

/// <summary>
/// ST-009, US-09 (tačka 1): promena stanja materijala iz objavljen u povučen.
/// Po ADR-0005 model ne proverava stanje; to radi slučaj upotrebe.
/// </summary>
[TestFixture]
public sealed class MaterialWithdrawTests
{
    private static Material Draft() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", "Uvod");

    private static Material Published()
    {
        var material = Draft();
        material.Publish();
        return material;
    }

    // Pozitivno ponašanje

    [Test]
    public void Withdraw_ChangesPublishedToWithdrawn()
    {
        var material = Published();

        material.Withdraw();

        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
    }

    [Test]
    public void Withdraw_DoesNotDeleteOrChangeOtherFields()
    {
        var material = Draft();
        var modifiedAt = new DateTimeOffset(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);
        material.UpdateDetails("Predavanje 2", "Novi opis", modifiedAt);
        material.Publish();

        material.Withdraw();

        Assert.Multiple(() =>
        {
            Assert.That(material.Name, Is.EqualTo("Predavanje 2"));
            Assert.That(material.Description, Is.EqualTo("Novi opis"));
            Assert.That(material.LastModifiedAt, Is.EqualTo(modifiedAt));
        });
    }

    // Pravilo „povući se može samo objavljen materijal” proverava WithdrawMaterialHandler
    // (materijal.nije_objavljen, ADR-0005), pa su testovi za nacrt i već povučen materijal
    // u WithdrawMaterialHandlerTests. Model samo menja stanje.

    // US-09, tačka 2: povučen materijal se može ponovo objaviti.

    [Test]
    public void Publish_Withdrawn_ChangesBackToPublished()
    {
        var material = Published();
        material.Withdraw();

        material.Publish();

        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    [Test]
    public void Publish_Withdrawn_KeepsNameAndDescription()
    {
        var material = Published();
        material.Withdraw();

        material.Publish();

        Assert.Multiple(() =>
        {
            Assert.That(material.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(material.Description, Is.EqualTo("Uvod"));
        });
    }

    [Test]
    public void PublishAndWithdraw_CanRepeatSeveralTimes()
    {
        var material = Published();

        for (var i = 0; i < 3; i++)
        {
            material.Withdraw();
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
            material.Publish();
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
        }
    }
}
