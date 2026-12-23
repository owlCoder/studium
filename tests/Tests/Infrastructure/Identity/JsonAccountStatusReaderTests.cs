using Infrastructure.Identity;
using NUnit.Framework;
using Application.Identity;
using Infrastructure.Users;

namespace Tests.Infrastructure.Identity;

[TestFixture]
public sealed class JsonAccountStatusReaderTests
{
    [Test]
    public async Task NepoznatNalog_NijeAktivan()
    {
        var reader = IdentityTestFiles.Accounts();

        Assert.That(await reader.IsActiveAsync(Guid.NewGuid()), Is.False);
    }

    [Test]
    public async Task AktiviranPaDeaktiviranNalog_ViseNijeAktivan()
    {
        var reader = IdentityTestFiles.Accounts();
        var userId = Guid.NewGuid();

        reader.Activate(userId);
        Assert.That(await reader.IsActiveAsync(userId), Is.True);

        reader.Deactivate(userId);
        Assert.That(await reader.IsActiveAsync(userId), Is.False);
    }

    [Test]
    public void Activate_OdbijaPrazanId()
    {
        var reader = IdentityTestFiles.Accounts();

        Assert.That(reader.Activate(Guid.Empty).Error, Is.EqualTo(SessionErrorCodes.UserRequired));
        Assert.That(reader.Deactivate(Guid.Empty).Error, Is.EqualTo(SessionErrorCodes.UserRequired));
    }

    [Test]
    public async Task StanjeNalogaOstajePoslePonovnogPokretanja()
    {
        var path = IdentityTestFiles.NewPath();
        var users = new InMemoryUserRepository();
        var userId = Guid.NewGuid();

        new JsonAccountStatusReader(path, users).Activate(userId);
        Assert.That(await new JsonAccountStatusReader(path, users).IsActiveAsync(userId), Is.True);

        new JsonAccountStatusReader(path, users).Deactivate(userId);
        Assert.That(await new JsonAccountStatusReader(path, users).IsActiveAsync(userId), Is.False);
    }
}
