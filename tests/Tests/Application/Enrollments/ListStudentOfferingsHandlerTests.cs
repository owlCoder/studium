using Application.Enrollments;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Enrollments;

[TestFixture]
public sealed class ListStudentOfferingsHandlerTests
{
    [Test]
    public async Task HandleAsync_SortiraPoGodiniPaPoNazivu()
    {
        //Arrange
        var studentId = Guid.NewGuid();
        IReadOnlyList<EnrolledOfferingDto> rows = new[]
        {
            new EnrolledOfferingDto(Guid.NewGuid(), "Osnove informacione bezbednosti", "2026/27"),
            new EnrolledOfferingDto(Guid.NewGuid(), "Baze podataka", "2025/26"),
            new EnrolledOfferingDto(Guid.NewGuid(), "Elementi razvoja softvera", "2026/27")
        };

        var reader = new Mock<IStudentOfferingsReader>();
        reader.Setup(x => x.ListActiveForStudentAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);

        //Act
        var result = await new ListStudentOfferingsHandler(reader.Object).HandleAsync(studentId);

        // Assert
        var names = result.Value is IReadOnlyList<EnrolledOfferingDto> offerings ? offerings.Select(x => x.CourseName) : Array.Empty<string>();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(names, Is.EqualTo(new[]
            {
                "Elementi razvoja softvera",
                "Osnove informacione bezbednosti",
                "Baze podataka"
            }));
        });
        reader.Verify(x => x.ListActiveForStudentAsync(studentId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_UklanjaDuplikateIstogIzvodjenja()
    {
        var studentId = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        IReadOnlyList<EnrolledOfferingDto> rows = new[]
        {
            new EnrolledOfferingDto(offeringId, "Elementi razvoja softvera", "2026/27"),
            new EnrolledOfferingDto(offeringId, "Elementi razvoja softvera", "2026/27")
        };

        var reader = new Mock<IStudentOfferingsReader>();
        reader.Setup(x => x.ListActiveForStudentAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);

        var result = await new ListStudentOfferingsHandler(reader.Object).HandleAsync(studentId);

        Assert.That(result.Value, Has.Count.EqualTo(1));
    }

    [Test] // Negativan scenario: prazan ID studenta je očekivani neuspeh, bez izuzetka i bez upita.
    public async Task HandleAsync_WhenStudentIdIsEmpty_ReturnsStudentRequired()
    {
        // Arrange
        var reader = new Mock<IStudentOfferingsReader>();
        var handler = new ListStudentOfferingsHandler(reader.Object);

        // Act
        var result = await handler.HandleAsync(Guid.Empty);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(StudentOfferingErrorCodes.StudentRequired));
            Assert.That(result.Value, Is.Empty);
        });
        reader.Verify(x => x.ListActiveForStudentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test] // Negativan scenario: otkazan zahtev vraća kod, bez izuzetka i bez upita.
    public async Task HandleAsync_WhenRequestIsCancelled_ReturnsRequestCancelled()
    {
        // Arrange
        var reader = new Mock<IStudentOfferingsReader>();
        var handler = new ListStudentOfferingsHandler(reader.Object);
        using var source = new CancellationTokenSource();
        source.Cancel();

        // Act
        var result = await handler.HandleAsync(Guid.NewGuid(), source.Token);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(StudentOfferingErrorCodes.RequestCancelled));
        });
        reader.Verify(x => x.ListActiveForStudentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

}
