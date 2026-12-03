using Application.Identity;
using Moq;
using NUnit.Framework;
using Domain.Common;

namespace Tests.Application.Identity;

[TestFixture]
public sealed class ResolveSessionUserHandlerTests
{
    private const string Token = "test-token";

    [TestCase("")]
    [TestCase("   ")]
    public async Task BezTokena_VracaGresku_INeCitaEvidencije(string token)
    {
        var sessions = new Mock<ISessionReader>(MockBehavior.Strict);
        var accounts = new Mock<IAccountStatusReader>(MockBehavior.Strict);

        var result = await new ResolveSessionUserHandler(sessions.Object, accounts.Object)
            .HandleAsync(token);

        Assert.That(result.IsSuccess, Is.False);
    }

    [Test]
    public async Task NevazecaSesija_VracaNeuspeh_INeProveravaNalog()
    {
        var sessions = new Mock<ISessionReader>();
        sessions.Setup(x => x.FindUserIdAsync(Token, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Failure(SessionErrorCodes.SessionNotFound, Guid.Empty));
        var accounts = new Mock<IAccountStatusReader>(MockBehavior.Strict);

        var result = await new ResolveSessionUserHandler(sessions.Object, accounts.Object)
            .HandleAsync(Token);

        Assert.That(result.IsSuccess, Is.False);
    }

    [Test] // Čitač koji vrati uspeh bez korisnika ne sme da propusti zahtev kao Guid.Empty.
    public async Task SesijaBezKorisnika_VracaSessionNotFound_INeProveravaNalog()
    {
        // Arrange
        var sessions = new Mock<ISessionReader>();
        sessions.Setup(x => x.FindUserIdAsync(Token, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(Guid.Empty));
        var accounts = new Mock<IAccountStatusReader>(MockBehavior.Strict);

        // Act
        var result = await new ResolveSessionUserHandler(sessions.Object, accounts.Object)
            .HandleAsync(Token);

        // Assert
        Assert.That(result.Error, Is.EqualTo(SessionErrorCodes.SessionNotFound));
    }

    [Test]
    public async Task VazecaSesija_AktivanNalog_VracaIdIzSesije()
    {
        var userId = Guid.NewGuid();
        var sessions = new Mock<ISessionReader>();
        sessions.Setup(x => x.FindUserIdAsync(Token, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(userId));
        var accounts = new Mock<IAccountStatusReader>();
        accounts.Setup(x => x.IsActiveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await new ResolveSessionUserHandler(sessions.Object, accounts.Object)
            .HandleAsync(Token);

        Assert.That(result.Value, Is.EqualTo(userId));
    }

    [Test]
    public async Task VazecaSesija_NeaktivanNalog_VracaNull()
    {
        var userId = Guid.NewGuid();
        var sessions = new Mock<ISessionReader>();
        sessions.Setup(x => x.FindUserIdAsync(Token, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(userId));
        var accounts = new Mock<IAccountStatusReader>();
        accounts.Setup(x => x.IsActiveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await new ResolveSessionUserHandler(sessions.Object, accounts.Object)
            .HandleAsync(Token);

        Assert.That(result.IsSuccess, Is.False);
    }

    [Test]
    public async Task DeaktivacijaIzmedjuDvaZahteva_DrugiZahtevOdbijen()
    {
        var userId = Guid.NewGuid();
        var sessions = new Mock<ISessionReader>();
        sessions.Setup(x => x.FindUserIdAsync(Token, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Guid>.Success(userId));
        var accounts = new Mock<IAccountStatusReader>();
        accounts.SetupSequence(x => x.IsActiveAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);
        var handler = new ResolveSessionUserHandler(sessions.Object, accounts.Object);

        var first = await handler.HandleAsync(Token);
        var second = await handler.HandleAsync(Token);

        Assert.That(first.Value, Is.EqualTo(userId));
        Assert.That(second.IsSuccess, Is.False);
        accounts.Verify(x => x.IsActiveAsync(userId, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
