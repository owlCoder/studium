using Application.Contributions;
using ConsoleUi;
using NUnit.Framework;

namespace Tests;

[TestFixture]
public class ContributionPrinterTests
{
    [Test]
    public void PrintList_Prazna_IspisujePoruku()
    {
        var writer = new StringWriter();

        ContributionPrinter.PrintList(Array.Empty<ContributionSummaryDto>(), writer);

        Assert.That(writer.ToString(), Does.Contain("Nema evidentiranih doprinosa"));
    }

    [Test]
    public void PrintList_SaDoprinosima_PrikazujeSkraceneIdIStanje()
    {
        var id = Guid.Parse("abcdef12-3456-7890-abcd-ef1234567890");
        var item = new ContributionSummaryDto(id, ContributionIds.Of(101), ContributionIds.Of(10), ContributionIds.Of(1), "Podnet", DateTime.Now, DateTime.Now);
        var writer = new StringWriter();

        ContributionPrinter.PrintList(new[] { item }, writer);

        var text = writer.ToString();
        Assert.That(text, Does.Contain("abcdef12"));
        Assert.That(text, Does.Not.Contain(id.ToString()));
        Assert.That(text, Does.Contain("Podnet"));
    }

    [Test]
    public void PrintDetails_SaIstorijom_IspisujeObeVerzije()
    {
        var taskId = ContributionIds.Of(101);
        var first = new ContributionRevisionDto(1, "Prvi opis", DateTime.Now, "Dopuni", Array.Empty<EvidenceDto>());
        var second = new ContributionRevisionDto(2, "Drugi opis", DateTime.Now, "", Array.Empty<EvidenceDto>());
        var dto = new ContributionDetailsDto(ContributionIds.Of(1), taskId, ContributionIds.Of(10), ContributionIds.Of(1), "Podnet", DateTime.Now, DateTime.Now, second, new[] { first, second });
        var writer = new StringWriter();

        ContributionPrinter.PrintDetails(dto, writer);

        var text = writer.ToString();
        Assert.That(text, Does.Contain("Prvi opis"));
        Assert.That(text, Does.Contain("Drugi opis"));
        Assert.That(text, Does.Contain("Napomena nastavnika: Dopuni"));
        Assert.That(text, Does.Contain($"zaduženje: {taskId}"));
        Assert.That(text, Does.Not.Contain("verifikovan"));
    }
}
