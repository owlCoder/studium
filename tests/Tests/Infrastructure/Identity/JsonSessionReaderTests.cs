using Infrastructure.Identity;
using NUnit.Framework;
using Application.Identity;
using Tests.Application.Activities;

namespace Tests.Infrastructure.Identity;

[TestFixture]
public sealed class JsonSessionReaderTests
{
    [Test]
    public async Task RegistrovanToken_VracaKorisnika()
    {
        var reader = IdentityTestFiles.Sessions();
        var userId = Guid.NewGuid();
        reader.Register("token-a", userId);

        Assert.That((await reader.FindUserIdAsync("token-a")).Value, Is.EqualTo(userId));
    }

    [Test]
    public async Task NepoznatToken_VracaSessionNotFound()
    {
        var reader = IdentityTestFiles.Sessions();
        reader.Register("token-a", Guid.NewGuid());

        Assert.That((await reader.FindUserIdAsync("token-b")).Error, Is.EqualTo(SessionErrorCodes.SessionNotFound));
    }

    [Test]
    public async Task OpozvanaSesija_ViseNeVazi()
    {
        var reader = IdentityTestFiles.Sessions();
        reader.Register("token-a", Guid.NewGuid());

        Assert.That(reader.Revoke("token-a"), Is.True);
        Assert.That((await reader.FindUserIdAsync("token-a")).IsSuccess, Is.False);
    }

    [Test]
    public void Register_OdbijaPrazanTokenIPrazanId()
    {
        var reader = IdentityTestFiles.Sessions();

        Assert.That(reader.Register(" ", Guid.NewGuid()).Error, Is.EqualTo(SessionErrorCodes.TokenRequired));
        Assert.That(reader.Register("token-a", Guid.Empty).Error, Is.EqualTo(SessionErrorCodes.UserRequired));
    }

    [Test]
    public async Task SesijaOstajePoslePonovnogPokretanja()
    {
        var path = IdentityTestFiles.NewPath();
        var userId = Guid.NewGuid();
        new JsonSessionReader(path, TimeProvider.System).Register("token-a", userId);

        var afterRestart = new JsonSessionReader(path, TimeProvider.System);

        Assert.That((await afterRestart.FindUserIdAsync("token-a")).Value, Is.EqualTo(userId));
    }

    [Test]
    public void FajlCuvaHesTokena_ANeSamToken()
    {
        var path = IdentityTestFiles.NewPath();

        new JsonSessionReader(path, TimeProvider.System).Register("tajni-token", Guid.NewGuid());

        Assert.That(File.ReadAllText(path), Does.Not.Contain("tajni-token"));
    }

    [TestCase("{ ovo nije json")]
    [TestCase("{\"version\":1,\"sessions\":null,\"accounts\":null}")]
    [TestCase("{\"version\":2,\"sessions\":[],\"accounts\":[]}")]
    public async Task NeispravanFajl_SesijaSeNeNalazi_IFajlSeNePrepisuje(string fileContent)
    {
        var path = IdentityTestFiles.NewPath();
        File.WriteAllText(path, fileContent);
        var reader = new JsonSessionReader(path, TimeProvider.System);

        var found = await reader.FindUserIdAsync("token-a");
        var registered = reader.Register("token-a", Guid.NewGuid());

        Assert.That(found.Error, Is.EqualTo(SessionErrorCodes.SessionNotFound));
        Assert.That(registered.Error, Is.EqualTo(SessionErrorCodes.StorageUnavailable));
        Assert.That(File.ReadAllText(path), Is.EqualTo(fileContent));
    }

    [Test]
    public async Task IsteklaSesija_SeNeNalazi()
    {
        var path = IdentityTestFiles.NewPath();
        var start = new DateTimeOffset(2026, 12, 24, 8, 0, 0, TimeSpan.Zero);
        new JsonSessionReader(path, new FixedTimeProvider(start)).Register("token-a", Guid.NewGuid());

        var later = new JsonSessionReader(path, new FixedTimeProvider(start + JsonSessionReader.Lifetime));

        Assert.That((await later.FindUserIdAsync("token-a")).Error, Is.EqualTo(SessionErrorCodes.SessionNotFound));
    }
}
