using System.Net;
using System.Net.Http.Json;
using Application.Users;
using Domain.Users;
using Infrastructure.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class UserEmailConfirmationTests
{
    private InMemoryUserRepository _userRepository = null!;

    [SetUp]
    public void SetUp()
    {
        _userRepository = new InMemoryUserRepository(DemoUsers.Seed());
    }

    [Test]
    public async Task SetAndConfirmEmail_MarksUserEmailAsVerified()
    {
        var createHandler = new CreateUserHandler(_userRepository);
        var user = await createHandler.HandleAsync(new CreateUserCommand(
            "Ana", "Petrović", "ana.petrovic", UserRole.Student));

        var setEmailHandler = new SetUserEmailHandler(_userRepository);
        var updated = await setEmailHandler.HandleAsync(new SetUserEmailCommand(user.Id, "Ana.Petrovic@Example.com"));

        Assert.That(updated.Email, Is.EqualTo("ana.petrovic@example.com"));
        Assert.That(updated.IsEmailConfirmed, Is.False);

        var confirmHandler = new ConfirmUserEmailHandler(_userRepository);
        var confirmed = await confirmHandler.HandleAsync(new ConfirmUserEmailCommand(user.Id));

        Assert.That(confirmed.IsEmailConfirmed, Is.True);
    }

    [Test]
    public async Task ChangingConfirmedEmail_ResetsConfirmationFlag()
    {
        var createHandler = new CreateUserHandler(_userRepository);
        var user = await createHandler.HandleAsync(new CreateUserCommand(
            "Marko", "Marković", "marko.markovic", UserRole.Student));

        var setEmailHandler = new SetUserEmailHandler(_userRepository);
        var confirmHandler = new ConfirmUserEmailHandler(_userRepository);

        await setEmailHandler.HandleAsync(new SetUserEmailCommand(user.Id, "marko.stari@example.com"));
        await confirmHandler.HandleAsync(new ConfirmUserEmailCommand(user.Id));
        Assert.That(user.IsEmailConfirmed, Is.True);

        // Promjena email adrese mora poništiti prethodnu potvrdu
        await setEmailHandler.HandleAsync(new SetUserEmailCommand(user.Id, "marko.novi@example.com"));
        Assert.That(user.Email, Is.EqualTo("marko.novi@example.com"));
        Assert.That(user.IsEmailConfirmed, Is.False);
    }

    [Test]
    public async Task ConfirmEmail_WithoutEmailOrAlreadyConfirmed_ThrowsInvalidOperationException()
    {
        var createHandler = new CreateUserHandler(_userRepository);
        var user = await createHandler.HandleAsync(new CreateUserCommand(
            "Jelena", "Jovanović", "jelena.jovanovic", UserRole.Nastavnik));

        var confirmHandler = new ConfirmUserEmailHandler(_userRepository);

        // Nema unesenog emaila
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await confirmHandler.HandleAsync(new ConfirmUserEmailCommand(user.Id)));

        var setEmailHandler = new SetUserEmailHandler(_userRepository);
        await setEmailHandler.HandleAsync(new SetUserEmailCommand(user.Id, "jelena@example.com"));
        await confirmHandler.HandleAsync(new ConfirmUserEmailCommand(user.Id));

        // Već potvrđen email
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await confirmHandler.HandleAsync(new ConfirmUserEmailCommand(user.Id)));
    }

    [Test]
    public async Task HttpFlow_EnterAndConfirmEmail_WorksEndToEnd()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var registerResponse = await client.PostAsJsonAsync("/users", new
        {
            firstName = "Milica",
            lastName = "Milić",
            username = "milica.milic",
            role = UserRole.Student
        });
        Assert.That(registerResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var created = await registerResponse.Content.ReadFromJsonAsync<UserEmailDto>();

        var setResponse = await client.PostAsJsonAsync($"/users/{created!.Id}/email", new
        {
            email = "milica@example.com"
        });
        Assert.That(setResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var afterSet = await setResponse.Content.ReadFromJsonAsync<UserEmailDto>();
        Assert.That(afterSet!.IsEmailConfirmed, Is.False);

        var confirmResponse = await client.PostAsync($"/users/{created.Id}/email/confirm", content: null);
        Assert.That(confirmResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var afterConfirm = await confirmResponse.Content.ReadFromJsonAsync<UserEmailDto>();
        Assert.That(afterConfirm!.IsEmailConfirmed, Is.True);
    }

    private sealed record UserEmailDto(Guid Id, string? Email, bool IsEmailConfirmed);
}
