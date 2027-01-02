using Application.Academic;
using Application.Enrollments;
using Domain.Academic;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Enrollments;

// US-7.1 i ST-004: arhivirano izvođenje se ne prikazuje studentu.
[TestFixture]
public sealed class NonArchivedStudentOfferingsReaderTests
{
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly EnrolledOfferingDto Ers = new(Guid.NewGuid(), "Elementi razvoja softvera", "2026/27");
    private static readonly EnrolledOfferingDto Oib = new(Guid.NewGuid(), "Osnove informacione bezbednosti", "2025/26");

    private static NonArchivedStudentOfferingsReader Reader(Mock<IOfferingStatusReader> statuses, params EnrolledOfferingDto[] offerings)
    {
        var inner = new Mock<IStudentOfferingsReader>();
        inner.Setup(x => x.ListActiveForStudentAsync(Student, It.IsAny<CancellationToken>())).ReturnsAsync((IReadOnlyList<EnrolledOfferingDto>)offerings);
        return new NonArchivedStudentOfferingsReader(inner.Object, statuses.Object);
    }

    private static Mock<IOfferingStatusReader> Statuses(params OfferingStatus[] statuses)
    {
        var reader = new Mock<IOfferingStatusReader>();
        reader.Setup(x => x.ListStatusesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync((IReadOnlyList<OfferingStatus>)statuses);
        return reader;
    }

    [Test]
    public async Task ArhiviranoIzvodjenje_SeNePrikazuje()
    {
        var statuses = Statuses(new OfferingStatus(Oib.OfferingId, OfferingState.Completed, IsArchived: true));

        var result = await Reader(statuses, Ers, Oib).ListActiveForStudentAsync(Student);

        Assert.That(result.Select(x => x.OfferingId), Is.EqualTo(new[] { Ers.OfferingId }));
    }

    [Test]
    public async Task ZavrsenoNearhiviranoIzvodjenje_OstajeVidljivo()
    {
        var statuses = Statuses(new OfferingStatus(Oib.OfferingId, OfferingState.Completed, IsArchived: false));

        var result = await Reader(statuses, Ers, Oib).ListActiveForStudentAsync(Student);

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task IzvodjenjeKojeSt004NePoznaje_SePrikazuje()
    {
        var result = await Reader(Statuses(), Ers).ListActiveForStudentAsync(Student);

        Assert.That(result.Select(x => x.OfferingId), Is.EqualTo(new[] { Ers.OfferingId }));
    }

    [Test]
    public async Task StudentBezIzvodjenja_St004SeNePita()
    {
        var statuses = Statuses();

        var result = await Reader(statuses).ListActiveForStudentAsync(Student);

        Assert.That(result, Is.Empty);
        statuses.Verify(x => x.ListStatusesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
