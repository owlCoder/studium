using Domain.Common;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class ResultTests
{
    [Test]
    public void Success_HasNoError()
    {
        var result = Result.Success();

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.IsFailure, Is.False);
        Assert.That(result.Error, Is.Empty);
    }

    [Test]
    public void Failure_KeepsErrorMessage()
    {
        var result = Result.Failure("Greška.");

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Greška."));
    }

    [Test]
    public void GenericSuccess_CarriesValue()
    {
        var id = Guid.NewGuid();

        var result = Result<Guid>.Success(id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(id));
    }

    [Test]
    public void GenericFailure_HasDefaultValue()
    {
        var result = Result<Guid>.Failure("Ne postoji.");

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo("Ne postoji."));
        Assert.That(result.Value, Is.EqualTo(Guid.Empty));
    }
}
