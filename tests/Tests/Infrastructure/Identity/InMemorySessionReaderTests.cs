using Infrastructure.Identity;
using NUnit.Framework;
using Application.Identity;

namespace Tests.Infrastructure.Identity;

[TestFixture]
public sealed class InMemorySessionReaderTests
{
    [Test]
    public async Task RegistrovanToken_VracaKorisnika()
    {
        var reader = new InMemorySessionReader();
        var userId = Guid.NewGuid();
        reader.Register("token-a", userId);

        Assert.That((await reader.FindUserIdAsync("token-a")).Value, Is.EqualTo(userId));
    }

    [Test]
    public async Task NepoznatToken_VracaNull()
    {
        var reader = new InMemorySessionReader();
        reader.Register("token-a", Guid.NewGuid());

        Assert.That((await reader.FindUserIdAsync("token-b")).Error, Is.EqualTo(SessionErrorCodes.SessionNotFound));
    }

    [Test]
    public async Task OpozvanaSesija_ViseNeVazi()
    {
        var reader = new InMemorySessionReader();
        reader.Register("token-a", Guid.NewGuid());

        Assert.That(reader.Revoke("token-a"), Is.True);
        Assert.That((await reader.FindUserIdAsync("token-a")).IsSuccess, Is.False);
    }

    [Test]
    public void Register_OdbijaPrazanTokenIPrazanId()
    {
        var reader = new InMemorySessionReader();

        Assert.That(reader.Register(" ", Guid.NewGuid()).Error, Is.EqualTo(SessionErrorCodes.TokenRequired));
        Assert.That(reader.Register("token-a", Guid.Empty).Error, Is.EqualTo(SessionErrorCodes.UserRequired));
    }
}
