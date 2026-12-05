using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using NUnit.Framework;

namespace Tests.Integration;

[TestFixture]
public sealed class AccountFlowTests
{
    private const string Username = "Ana.Petrovic";
    private const string DemoPassword = "Demo-Lozinka-1";
    private const string NewPassword = "Nova-Lozinka-2";

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<HttpResponseMessage> LoginAsync(string password)
        => await _client.PostAsJsonAsync("/api/auth/login",
            new { username = Username, password });

    private async Task<string> LoginAndGetTokenAsync(string password = DemoPassword)
    {
        var response = await LoginAsync(password);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.Token;
    }

    private static HttpRequestMessage Post(string url, string? token, object? body = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return request;
    }

    private static HttpRequestMessage Get(string url, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private async Task<HttpStatusCode> SessionStatusAsync(string token)
        => (await _client.SendAsync(Get("/api/auth/session", token))).StatusCode;

    private async Task<HttpStatusCode> ChangePasswordAsync(string token, string current, string next)
        => (await _client.SendAsync(Post("/api/auth/change-password", token,
            new { currentPassword = current, newPassword = next }))).StatusCode;
    private async Task<string> LoginAdminAndGetTokenAsync()
{
    var response = await _client.PostAsJsonAsync(
        "/api/auth/login",
        new
        {
            username = "admin",
            password = DemoPassword
        });

    Assert.That(response.StatusCode,
        Is.EqualTo(HttpStatusCode.OK));

    var body = await response.Content
        .ReadFromJsonAsync<LoginResponse>();

    return body!.Token;
}

private async Task<HttpStatusCode> CourseStatusAsync(string token)
{
    var response = await _client.SendAsync(
        Get("/courses", token));

    return response.StatusCode;
}
    [Test]
    public async Task ChangePassword_WithoutToken_Returns401()
    {
        var response = await _client.SendAsync(Post("/api/auth/change-password", null,
            new { currentPassword = DemoPassword, newPassword = NewPassword }));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Logout_WithoutToken_Returns401()
    {
        var response = await _client.SendAsync(Post("/api/auth/logout", null));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Login_ThenChangePassword_NewPasswordWorksAndOldOneIsRejected()
    {
        var token = await LoginAndGetTokenAsync();

        Assert.That(await ChangePasswordAsync(token, DemoPassword, NewPassword),
            Is.EqualTo(HttpStatusCode.NoContent));

        var withOld = await LoginAsync(DemoPassword);
        var withNew = await LoginAsync(NewPassword);

        Assert.That(withOld.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(withNew.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task ChangePassword_WithWrongCurrentPassword_Returns400_AndKeepsOldPassword()
    {
        var token = await LoginAndGetTokenAsync();

        Assert.That(await ChangePasswordAsync(token, "Pogresna-Lozinka-9", NewPassword),
            Is.EqualTo(HttpStatusCode.BadRequest));

        var stillOld = await LoginAsync(DemoPassword);
        Assert.That(stillOld.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Login_ThenLogout_OldSessionIsRejected()
    {
        var token = await LoginAndGetTokenAsync();
        Assert.That(await SessionStatusAsync(token), Is.EqualTo(HttpStatusCode.OK));

        var logout = await _client.SendAsync(Post("/api/auth/logout", token));
        Assert.That(logout.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        Assert.That(await SessionStatusAsync(token), Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await ChangePasswordAsync(token, DemoPassword, NewPassword),
            Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Logout_OnOneDevice_DoesNotAffectTheOtherDevice()
    {
        var phone = await LoginAndGetTokenAsync();
        var laptop = await LoginAndGetTokenAsync();

        var logout = await _client.SendAsync(Post("/api/auth/logout", phone));
        Assert.That(logout.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        Assert.That(await SessionStatusAsync(phone), Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await SessionStatusAsync(laptop), Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Logout_TwiceWithTheSameToken_SecondAttemptIsRejected()
    {
        var token = await LoginAndGetTokenAsync();

        var first = await _client.SendAsync(Post("/api/auth/logout", token));
        var second = await _client.SendAsync(Post("/api/auth/logout", token));

        Assert.That(first.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That(second.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task ChangePassword_RevokesTheOtherDevice_AndKeepsTheCurrentOne()
    {
        var phone = await LoginAndGetTokenAsync();
        var laptop = await LoginAndGetTokenAsync();

        Assert.That(await ChangePasswordAsync(phone, DemoPassword, NewPassword),
            Is.EqualTo(HttpStatusCode.NoContent));

        // Token izdat pre promene lozinke, sa drugog uređaja, više ne važi.
        Assert.That(await SessionStatusAsync(laptop), Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await ChangePasswordAsync(laptop, NewPassword, "Treca-Lozinka-3"),
            Is.EqualTo(HttpStatusCode.Unauthorized));

        // Sesija sa koje je lozinka promenjena ostaje važeća.
        Assert.That(await SessionStatusAsync(phone), Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task ChangePassword_WithWrongCurrentPassword_DoesNotRevokeTheOtherDevice()
    {
        var phone = await LoginAndGetTokenAsync();
        var laptop = await LoginAndGetTokenAsync();

        Assert.That(await ChangePasswordAsync(phone, "Pogresna-Lozinka-9", NewPassword),
            Is.EqualTo(HttpStatusCode.BadRequest));

        Assert.That(await SessionStatusAsync(phone), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await SessionStatusAsync(laptop), Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task ChangePassword_ThenLoginAgain_NewSessionIsAccepted()
    {
        var oldToken = await LoginAndGetTokenAsync();
        var current = await LoginAndGetTokenAsync();

        await ChangePasswordAsync(current, DemoPassword, NewPassword);

        // Mala pauza, da nova sesija sigurno nastane posle trenutka promene lozinke.
        await Task.Delay(50);

        var newToken = await LoginAndGetTokenAsync(NewPassword);

        Assert.That(await SessionStatusAsync(newToken), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await SessionStatusAsync(oldToken), Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Logout_ThenLoginAgain_NewSessionIsAccepted()
    {
        var oldToken = await LoginAndGetTokenAsync();
        await _client.SendAsync(Post("/api/auth/logout", oldToken));

        var newToken = await LoginAndGetTokenAsync();

        Assert.That(await SessionStatusAsync(newToken), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await SessionStatusAsync(oldToken), Is.EqualTo(HttpStatusCode.Unauthorized));
    }
    [Test]
public async Task ChangePassword_DoesNotAffectAnotherUser()
{
    var anaToken = await LoginAndGetTokenAsync();

    // Prijava drugog korisnika.
    var adminLogin = await _client.PostAsJsonAsync(
        "/api/auth/login",
        new
        {
            username = "admin",
            password = DemoPassword
        });

    Assert.That(adminLogin.StatusCode,
        Is.EqualTo(HttpStatusCode.OK));

    var adminBody = await adminLogin.Content
        .ReadFromJsonAsync<LoginResponse>();

    var adminToken = adminBody!.Token;

    // Ana menja svoju lozinku.
    Assert.That(
        await ChangePasswordAsync(
            anaToken, DemoPassword, NewPassword),
        Is.EqualTo(HttpStatusCode.NoContent));

    // Administratorova stara lozinka i dalje važi.
    var adminLoginAfter = await _client.PostAsJsonAsync(
        "/api/auth/login",
        new
        {
            username = "admin",
            password = DemoPassword
        });

    Assert.That(adminLoginAfter.StatusCode,
        Is.EqualTo(HttpStatusCode.OK));

    // Anina nova lozinka ne važi za administratora.
    var adminLoginWithNewPassword =
        await _client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                username = "admin",
                password = NewPassword
            });

    Assert.That(adminLoginWithNewPassword.StatusCode,
        Is.EqualTo(HttpStatusCode.Unauthorized));

    // Administratorova postojeća sesija ostaje aktivna.
    Assert.That(await SessionStatusAsync(adminToken),
        Is.EqualTo(HttpStatusCode.OK));
}
[Test]
public async Task ChangePassword_WithForeignUserId_ChangesOnlyOwnPassword()
{
    var token = await LoginAndGetTokenAsync();

    var response = await _client.SendAsync(
        Post("/api/auth/change-password", token,
            new
            {
                userId = "dddddddd-dddd-dddd-dddd-dddddddddddd",
                currentPassword = DemoPassword,
                newPassword = NewPassword
            }));

    Assert.That(response.StatusCode,
        Is.EqualTo(HttpStatusCode.NoContent));

    // Anina lozinka je promenjena.
    var anaLogin = await LoginAsync(NewPassword);

    Assert.That(anaLogin.StatusCode,
        Is.EqualTo(HttpStatusCode.OK));

    // Administratorova lozinka nije promenjena.
    var adminLogin = await _client.PostAsJsonAsync(
        "/api/auth/login",
        new
        {
            username = "admin",
            password = DemoPassword
        });

    Assert.That(adminLogin.StatusCode,
        Is.EqualTo(HttpStatusCode.OK));
}
[Test]
public async Task ChangePassword_Twice_KeepsOnlyLatestSession()
{
    const string ThirdPassword = "Treca-Lozinka-3";

    // Prijava na dva uređaja.
    var laptop = await LoginAndGetTokenAsync();
    var phone = await LoginAndGetTokenAsync();

    // Prva promena lozinke sa laptopa.
    Assert.That(
        await ChangePasswordAsync(
            laptop, DemoPassword, NewPassword),
        Is.EqualTo(HttpStatusCode.NoContent));

    Assert.That(await SessionStatusAsync(laptop),
        Is.EqualTo(HttpStatusCode.OK));

    Assert.That(await SessionStatusAsync(phone),
        Is.EqualTo(HttpStatusCode.Unauthorized));

    // Ponovna prijava na telefonu.
    var newPhone = await LoginAndGetTokenAsync(NewPassword);

    Assert.That(await SessionStatusAsync(newPhone),
        Is.EqualTo(HttpStatusCode.OK));

    // Druga promena lozinke, sada sa telefona.
    Assert.That(
        await ChangePasswordAsync(
            newPhone, NewPassword, ThirdPassword),
        Is.EqualTo(HttpStatusCode.NoContent));

    // Samo poslednja zadržana sesija ostaje aktivna.
    Assert.That(await SessionStatusAsync(newPhone),
        Is.EqualTo(HttpStatusCode.OK));

    Assert.That(await SessionStatusAsync(laptop),
        Is.EqualTo(HttpStatusCode.Unauthorized));

    Assert.That(await SessionStatusAsync(phone),
        Is.EqualTo(HttpStatusCode.Unauthorized));

    // Samo poslednja lozinka omogućava prijavu.
    Assert.That((await LoginAsync(DemoPassword)).StatusCode,
        Is.EqualTo(HttpStatusCode.Unauthorized));

    Assert.That((await LoginAsync(NewPassword)).StatusCode,
        Is.EqualTo(HttpStatusCode.Unauthorized));

    Assert.That((await LoginAsync(ThirdPassword)).StatusCode,
        Is.EqualTo(HttpStatusCode.OK));
}
[Test]
public async Task Logout_RevokesAccessToProtectedCourses()
{
    // Arrange
    var token = await LoginAdminAndGetTokenAsync();

    Assert.That(
        await CourseStatusAsync(token),
        Is.EqualTo(HttpStatusCode.OK));

    // Act
    var logoutResponse = await _client.SendAsync(
        Post("/api/auth/logout", token));

    // Assert
    Assert.That(logoutResponse.StatusCode,
        Is.EqualTo(HttpStatusCode.NoContent));

    Assert.That(
        await CourseStatusAsync(token),
        Is.EqualTo(HttpStatusCode.Unauthorized));
}
[Test]
public async Task ChangePassword_RevokesOtherSessionAccessToProtectedCourses()
{
    // Arrange
    var laptopToken = await LoginAdminAndGetTokenAsync();
    var phoneToken = await LoginAdminAndGetTokenAsync();

    Assert.That(laptopToken, Is.Not.EqualTo(phoneToken));

    Assert.That(
        await CourseStatusAsync(laptopToken),
        Is.EqualTo(HttpStatusCode.OK));

    Assert.That(
        await CourseStatusAsync(phoneToken),
        Is.EqualTo(HttpStatusCode.OK));

    // Act
    var changeStatus = await ChangePasswordAsync(
        laptopToken,
        DemoPassword,
        NewPassword);

    // Assert
    Assert.That(changeStatus,
        Is.EqualTo(HttpStatusCode.NoContent));

    Assert.That(
        await CourseStatusAsync(laptopToken),
        Is.EqualTo(HttpStatusCode.OK));

    Assert.That(
        await CourseStatusAsync(phoneToken),
        Is.EqualTo(HttpStatusCode.Unauthorized));
}
}
