using Application.Courses.Access;
using Domain.Common;
using Domain.Users;
using Moq;
using NUnit.Framework;

namespace Tests.Courses.Access;

/// <summary>
/// Testovi pravila ST-003 i kontrole pristupa pri svakom zahtevu (AuthorizeRequestHandler).
/// </summary>
[TestFixture]
public sealed class AuthorizeRequestHandlerTests
{
    private static readonly UserRole[] AdminOnly = [UserRole.Administrator];

    private static AccountInfo Account(
        Guid id,
        UserRole role = UserRole.Administrator,
        bool isActive = true,
        bool isActivated = true) =>
        new(id, role, isActive, isActivated);

    private static Result<AccountInfo> Found(AccountInfo account) =>
        Result<AccountInfo>.Success(account);

    private static Result<AccountInfo> NotFound() =>
        Result<AccountInfo>.Failure(UserErrorCodes.UserNotFound);

    private static (AuthorizeRequestHandler Handler, Mock<IAccountReader> Accounts) Create(
        AccountInfo? existingAccount)
    {
        var accounts = new Mock<IAccountReader>();
        accounts.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingAccount is null ? NotFound() : Found(existingAccount));

        return (new AuthorizeRequestHandler(accounts.Object), accounts);
    }

    // ---------- Nedostaje identitet ----------

    [Test]
    public async Task HandleAsync_ReturnsUnauthenticated_WhenUserIdIsNull_WithoutQueryingAccounts()
    {
        var (handler, accounts) = Create(existingAccount: null);

        var decision = await handler.HandleAsync(null, AdminOnly);

        Assert.That(decision, Is.EqualTo(AccessDecision.Unauthenticated));
        accounts.Verify(
            x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task HandleAsync_ReturnsUnauthenticated_WhenUserIdIsEmpty_WithoutQueryingAccounts()
    {
        var (handler, accounts) = Create(existingAccount: null);

        var decision = await handler.HandleAsync(Guid.Empty, AdminOnly);

        Assert.That(decision, Is.EqualTo(AccessDecision.Unauthenticated));
        accounts.Verify(
            x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ---------- Nepostojeći, deaktiviran ili neaktiviran nalog ----------

    [Test]
    public async Task HandleAsync_ReturnsUnauthenticated_WhenAccountDoesNotExist()
    {
        var userId = Guid.NewGuid();
        var (handler, accounts) = Create(existingAccount: null);

        var decision = await handler.HandleAsync(userId, AdminOnly);

        Assert.That(decision, Is.EqualTo(AccessDecision.Unauthenticated));
        accounts.Verify(
            x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(false, false)]
    public async Task HandleAsync_ReturnsUnauthenticated_WhenAccountIsInactiveOrNotActivated(
        bool isActive, bool isActivated)
    {
        var userId = Guid.NewGuid();
        var (handler, _) = Create(Account(userId, UserRole.Administrator, isActive, isActivated));

        var decision = await handler.HandleAsync(userId, AdminOnly);

        Assert.That(decision, Is.EqualTo(AccessDecision.Unauthenticated));
    }

    // ---------- Provera uloge ----------

    [TestCase(UserRole.Student)]
    [TestCase(UserRole.Nastavnik)]
    [TestCase(UserRole.Asistent)]
    public async Task HandleAsync_ReturnsForbidden_WhenRoleIsNotAllowed(UserRole role)
    {
        var userId = Guid.NewGuid();
        var (handler, _) = Create(Account(userId, role, isActive: true, isActivated: true));

        var decision = await handler.HandleAsync(userId, AdminOnly);

        Assert.That(decision, Is.EqualTo(AccessDecision.Forbidden));
    }

    [Test]
    public async Task HandleAsync_ReturnsAllowed_WhenAccountIsActiveActivatedAndHasAllowedRole()
    {
        var userId = Guid.NewGuid();
        var (handler, accounts) = Create(
            Account(userId, UserRole.Administrator, isActive: true, isActivated: true));

        var decision = await handler.HandleAsync(userId, AdminOnly);

        Assert.That(decision, Is.EqualTo(AccessDecision.Allowed));
        accounts.Verify(
            x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ---------- Prazna lista i više dozvoljenih uloga ----------

    [Test]
    public async Task HandleAsync_ReturnsForbidden_WhenAllowedRolesAreEmpty()
    {
        var userId = Guid.NewGuid();
        var (handler, _) = Create(Account(userId));

        var decision = await handler.HandleAsync(userId, Array.Empty<UserRole>());

        Assert.That(decision, Is.EqualTo(AccessDecision.Forbidden));
    }

    [TestCase(UserRole.Administrator, AccessDecision.Allowed)]
    [TestCase(UserRole.Nastavnik, AccessDecision.Allowed)]
    [TestCase(UserRole.Asistent, AccessDecision.Forbidden)]
    [TestCase(UserRole.Student, AccessDecision.Forbidden)]
    public async Task HandleAsync_ChecksRole_AgainstAllAllowedRoles(
        UserRole role, AccessDecision expected)
    {
        var userId = Guid.NewGuid();
        var (handler, _) = Create(Account(userId, role));

        var decision = await handler.HandleAsync(
            userId, [UserRole.Administrator, UserRole.Nastavnik]);

        Assert.That(decision, Is.EqualTo(expected));
    }

    // ---------- Provera pri svakom zahtevu ----------

    [Test]
    public async Task HandleAsync_DeniesNextRequest_AfterAccountIsDeactivated()
    {
        var userId = Guid.NewGuid();
        var accounts = new Mock<IAccountReader>();
        accounts.SetupSequence(x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Found(Account(userId)))
            .ReturnsAsync(Found(Account(userId, isActive: false)));
        var handler = new AuthorizeRequestHandler(accounts.Object);

        var before = await handler.HandleAsync(userId, AdminOnly);
        var after = await handler.HandleAsync(userId, AdminOnly);

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo(AccessDecision.Allowed));
            Assert.That(after, Is.EqualTo(AccessDecision.Unauthenticated));
        });
    }

    // ---------- Tehnička greška ----------

    [Test]
    public void HandleAsync_DoesNotSwallowReaderFailure()
    {
        var accounts = new Mock<IAccountReader>();
        accounts.Setup(x => x.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Izvor podataka nije dostupan."));
        var handler = new AuthorizeRequestHandler(accounts.Object);

        Assert.That(
            async () => await handler.HandleAsync(Guid.NewGuid(), AdminOnly),
            Throws.TypeOf<InvalidOperationException>());
    }
}
