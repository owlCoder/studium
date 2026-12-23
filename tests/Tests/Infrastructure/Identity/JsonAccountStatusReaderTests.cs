using Infrastructure.Identity;
using NUnit.Framework;
using Application.Identity;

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
}
