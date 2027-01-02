using Moq;
using NUnit.Framework;
using Application.Users;
using Domain.Common;
using Domain.Users;
using Infrastructure.Users;

namespace Tests.Application;

[TestFixture]
public sealed class CreateUserHandlerTests
{
    // Jedino mesto u fajlu gde se pravi mock. Pravi repozitorijum vraća Result iz AddAsync,
    // pa ga i mock mora vraćati (Moq bi inače vratio null i striktna provera u handleru bi pukla).
    private static Mock<IUserRepository> CreateRepoMock()
    {
        var repoMock = new Mock<IUserRepository>();
        repoMock
            .Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        return repoMock;
    }

    private static User NewUser() => new(Guid.NewGuid(), "Ana", "Petrović", "ana", UserRole.Student);

    // ---------- CreateAsync: Result umesto izuzetaka ----------

    [Test]
    public async Task CreateAsync_CreatesUser_WhenDataIsValid()
    {
        // Arrange
        var repoMock = CreateRepoMock();
        // GetByUsernameAsync po defaultu vraća null, što znači "nema duplikata"

        var handler = new CreateUserHandler(repoMock.Object);
        var command = new CreateUserCommand("Ana", "Petrović", "Ana.Petrovic", UserRole.Student);

        // Act
        var result = await handler.CreateAsync(command);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        var user = result.Value!;
        Assert.That(user, Is.Not.Null);
        Assert.That(user.Id, Is.Not.EqualTo(Guid.Empty));
        Assert.That(user.FirstName, Is.EqualTo("Ana"));
        Assert.That(user.LastName, Is.EqualTo("Petrović"));
        Assert.That(user.Username, Is.EqualTo("ana.petrovic")); // Provera normalizacije
        Assert.That(user.Role, Is.EqualTo(UserRole.Student));

        // Provera da je AddAsync pozvan tačno jednom
        repoMock.Verify(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateAsync_NormalizesUsername_BeforeCheckingRepository()
    {
        // Arrange
        var repoMock = CreateRepoMock();
        var handler = new CreateUserHandler(repoMock.Object);
        var command = new CreateUserCommand("Ana", "Petrović", "  Ana.Petrovic  ", UserRole.Student);

        // Act
        await handler.CreateAsync(command);

        // Assert
        // Proveravamo da li je repozitorijum dobio već normalizovan username
        repoMock.Verify(x => x.GetByUsernameAsync("ana.petrovic", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateAsync_StoresNormalizedEmail_WhenEmailIsValid()
    {
        var repoMock = CreateRepoMock();
        var handler = new CreateUserHandler(repoMock.Object);
        var command = new CreateUserCommand("Ana", "Petrović", "ana", UserRole.Student, "  Ana@Example.com ");

        var result = await handler.CreateAsync(command);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Email, Is.EqualTo("ana@example.com"));
        Assert.That(result.Value.IsEmailConfirmed, Is.False);
    }

    [TestCase("", "Petrović", "ana", UserErrorCodes.FirstNameRequired)]
    [TestCase("Ana", "", "ana", UserErrorCodes.LastNameRequired)]
    [TestCase("Ana", "Petrović", "", UserErrorCodes.UsernameRequired)]
    [TestCase("  ", "Petrović", "ana", UserErrorCodes.FirstNameRequired)]
    public async Task CreateAsync_ReturnsFailure_WhenFieldsAreEmpty(
        string firstName, string lastName, string username, string expectedError)
    {
        // Arrange
        var repoMock = CreateRepoMock();
        var handler = new CreateUserHandler(repoMock.Object);
        var command = new CreateUserCommand(firstName, lastName, username, UserRole.Student);

        // Act
        var result = await handler.CreateAsync(command);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(expectedError));

        // Neispravan unos ne sme da dotakne repozitorijum
        repoMock.Verify(x => x.GetByUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        repoMock.Verify(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestCase("bez-monkeya")]
    [TestCase("@pocetak.com")]
    [TestCase("kraj@")]
    [TestCase("dva@@monkeya.com")]
    [TestCase("ima razmak@example.com")]
    public async Task CreateAsync_ReturnsFailure_WhenEmailFormatIsInvalid(string email)
    {
        var repoMock = CreateRepoMock();
        var handler = new CreateUserHandler(repoMock.Object);
        var command = new CreateUserCommand("Ana", "Petrović", "ana", UserRole.Student, email);

        var result = await handler.CreateAsync(command);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.EmailInvalid));
        repoMock.Verify(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateAsync_ReturnsFailure_WhenRoleIsUnknown()
    {
        var handler = new CreateUserHandler(CreateRepoMock().Object);
        var command = new CreateUserCommand("Ana", "Petrović", "ana", (UserRole)999);

        var result = await handler.CreateAsync(command);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.RoleInvalid));
    }

    [Test]
    public async Task CreateAsync_ReturnsFailure_WhenCommandIsNull()
    {
        var handler = new CreateUserHandler(CreateRepoMock().Object);

        var result = await handler.CreateAsync(null!);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(CreateUserHandler.CommandRequiredError));
    }

    [Test]
    public async Task CreateAsync_ReturnsUsernameTaken_WhenUsernameIsDuplicate()
    {
        // Arrange
        var repoMock = CreateRepoMock();
        var existingUser = new User(Guid.NewGuid(), "Postojeći", "Korisnik", "ana.petrovic", UserRole.Student);

        // Simuliramo da repozitorijum već ima korisnika sa tim imenom
        repoMock.Setup(x => x.GetByUsernameAsync("ana.petrovic", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existingUser);

        var handler = new CreateUserHandler(repoMock.Object);
        var command = new CreateUserCommand("Ana", "Petrović", "Ana.Petrovic", UserRole.Student);

        // Act
        var result = await handler.CreateAsync(command);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UsernameTaken));

        // Proveravamo da AddAsync NIJE pozvan jer je duplikat odbijen pre upisa
        repoMock.Verify(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateAsync_PassesThroughRepositoryError_WhenAddIsRejected()
    {
        // Trka: provera je prošla, ali je drugi zahtev u međuvremenu upisao isto korisničko ime.
        var repoMock = CreateRepoMock();
        repoMock.Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Failure(UserErrorCodes.UsernameTaken));

        var handler = new CreateUserHandler(repoMock.Object);
        var command = new CreateUserCommand("Ana", "Petrović", "ana", UserRole.Student);

        var result = await handler.CreateAsync(command);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.UsernameTaken));
    }

    [Test]
    public async Task CreateAsync_OnlyOneUserCreated_WhenParallelRequestsHaveSameUsername()
    {
        // Arrange
        // Ovde koristimo PRAVI InMemoryUserRepository jer Moq ne može da testira thread-safety
        var repo = new InMemoryUserRepository();
        var handler = new CreateUserHandler(repo);
        const int parallelCount = 10;
        const string username = "test.user";

        // Barrier osigurava da svi taskovi krenu u isto vreme
        using var barrier = new Barrier(parallelCount);

        var tasks = Enumerable.Range(0, parallelCount).Select(_ => Task.Run(async () =>
        {
            barrier.SignalAndWait();
            var result = await handler.CreateAsync(new CreateUserCommand("Test", "User", username, UserRole.Student));
            return result.IsSuccess; // true = uspešno, false = odbijen kao duplikat
        }));

        // Act
        var results = await Task.WhenAll(tasks);

        // Assert
        // Očekujemo da je TAČNO JEDAN task uspeo.
        Assert.That(results.Count(success => success), Is.EqualTo(1));
    }

    // ---------- HandleAsync: prelazni omotač za postojeće pozivaoce ----------

    [Test]
    public async Task HandleAsync_ReturnsUser_WhenDataIsValid()
    {
        var handler = new CreateUserHandler(CreateRepoMock().Object);

        var user = await handler.HandleAsync(new CreateUserCommand("Ana", "Petrović", "Ana.Petrovic", UserRole.Student));

        Assert.That(user.Username, Is.EqualTo("ana.petrovic"));
    }

    [Test]
    public void HandleAsync_ThrowsArgumentException_WhenFieldsAreEmpty()
    {
        var handler = new CreateUserHandler(CreateRepoMock().Object);

        Assert.ThrowsAsync<ArgumentException>(async () =>
            await handler.HandleAsync(new CreateUserCommand("", "Petrović", "ana", UserRole.Student)));
    }

    [Test]
    public void HandleAsync_ThrowsInvalidOperationException_WhenUsernameIsDuplicate()
    {
        var repoMock = CreateRepoMock();
        var existing = new User(Guid.NewGuid(), "Postojeći", "Korisnik", "ana.petrovic", UserRole.Student);
        repoMock.Setup(x => x.GetByUsernameAsync("ana.petrovic", It.IsAny<CancellationToken>()))
                .ReturnsAsync(existing);
        var handler = new CreateUserHandler(repoMock.Object);

        var ex = Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await handler.HandleAsync(new CreateUserCommand("Ana", "Petrović", "Ana.Petrovic", UserRole.Student)));

        Assert.That(ex!.Message, Does.Contain("duplikat").IgnoreCase);
    }

    [Test]
    public void HandleAsync_ThrowsInvalidOperationException_WhenRepositoryRejectsAddWithAnyCode()
    {
        var repoMock = CreateRepoMock();
        repoMock.Setup(x => x.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Failure("NekiDrugiKodRepozitorijuma"));
        var handler = new CreateUserHandler(repoMock.Object);

        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await handler.HandleAsync(new CreateUserCommand("Ana", "Petrović", "ana", UserRole.Student)));
    }

    // ---------- User.TryUpdateEmail (izmena u User.Email.cs) ----------

    [Test]
    public void TryUpdateEmail_NormalizesAndStores_WhenFormatIsValid()
    {
        var user = NewUser();

        var result = user.TryUpdateEmail("  Ana@Example.COM ");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(user.Email, Is.EqualTo("ana@example.com"));
    }

    [TestCase("bez-monkeya")]
    [TestCase("@pocetak.com")]
    [TestCase("kraj@")]
    [TestCase("dva@@monkeya.com")]
    [TestCase("ima razmak@example.com")]
    public void TryUpdateEmail_ReturnsFailure_AndKeepsPreviousEmail_WhenFormatIsInvalid(string invalid)
    {
        var user = NewUser();
        user.TryUpdateEmail("ana@example.com");

        var result = user.TryUpdateEmail(invalid);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrorCodes.EmailInvalid));
        Assert.That(user.Email, Is.EqualTo("ana@example.com"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void TryUpdateEmail_ClearsEmail_WhenValueIsBlank(string? blank)
    {
        var user = NewUser();
        user.TryUpdateEmail("ana@example.com");

        var result = user.TryUpdateEmail(blank);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(user.Email, Is.Null);
    }

    [Test]
    public void TryUpdateEmail_ResetsConfirmation_WhenAddressChanges()
    {
        var user = NewUser();
        user.TryUpdateEmail("ana@example.com");
        user.ConfirmEmail();
        Assert.That(user.IsEmailConfirmed, Is.True);

        user.TryUpdateEmail("druga@example.com");

        Assert.That(user.IsEmailConfirmed, Is.False);
    }

    [Test]
    public void UpdateEmail_StillThrowsArgumentException_ForLegacyCallers()
    {
        var user = NewUser();

        Assert.Throws<ArgumentException>(() => user.UpdateEmail("bez-monkeya"));
    }

    // Čuva da User.Create i TryUpdateEmail primenjuju ISTO pravilo za format adrese.
    [TestCase("ana@example.com", true)]
    [TestCase("  Ana@Example.COM  ", true)]
    [TestCase("ana.petrovic+test@example.com", true)]
    [TestCase("bez-monkeya", false)]
    [TestCase("@pocetak.com", false)]
    [TestCase("kraj@", false)]
    [TestCase("dva@@monkeya.com", false)]
    [TestCase("a@b@c.com", false)]
    [TestCase("ima razmak@example.com", false)]
    public void Create_And_TryUpdateEmail_AgreeOnEmailFormat(string email, bool expectedValid)
    {
        var created = User.Create(Guid.NewGuid(), "Ana", "Petrović", "ana", UserRole.Student, email);
        var updated = NewUser().TryUpdateEmail(email);

        Assert.That(created.IsSuccess, Is.EqualTo(expectedValid));
        Assert.That(updated.IsSuccess, Is.EqualTo(expectedValid));
    }
}
