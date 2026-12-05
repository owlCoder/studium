using Application.Contributions;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class ContributionErrorCodesTests
{
    [Test]
    public void Kodovi_SuRazliciti_UOblikuOblastRazlog()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ContributionErrorCodes.UserRequired, Is.Not.EqualTo(ContributionErrorCodes.NotAvailable));
            Assert.That(ContributionErrorCodes.UserRequired, Does.Match(@"^doprinos\.[a-z_]+$"));
            Assert.That(ContributionErrorCodes.NotAvailable, Does.Match(@"^doprinos\.[a-z_]+$"));
        });
    }

    [Test]
    public void MessageFor_NijeDostupan_NeOtkrivaDaLiDoprinosPostoji()
    {
        var message = ContributionErrorCodes.MessageFor(ContributionErrorCodes.NotAvailable);

        Assert.That(message, Is.EqualTo("Doprinos ne postoji ili nemate pravo pristupa."));
    }

    [Test]
    public void MessageFor_KorisnikObavezan_VracaPorukuOPrijavi()
    {
        var message = ContributionErrorCodes.MessageFor(ContributionErrorCodes.UserRequired);

        Assert.That(message, Is.Not.Empty);
        Assert.That(message, Is.Not.EqualTo(ContributionErrorCodes.MessageFor(ContributionErrorCodes.NotAvailable)));
    }

    [TestCase("")]
    [TestCase("nepoznat.kod")]
    public void MessageFor_NepoznatKod_VracaOpstuPoruku(string code)
    {
        Assert.That(ContributionErrorCodes.MessageFor(code), Is.Not.Empty);
    }
}
