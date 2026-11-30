using Domain.Common;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class ResultTests
{
    [Test]
    public void Success_CarriesValueAndNoError()
    {
        var result = Result<int>.Success(5);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.EqualTo(5));
            Assert.That(result.Error, Is.Empty);
        });
    }

    [Test]
    public void Failure_CarriesErrorAndNoValue()
    {
        var result = Result<string>.Failure("Naziv je obavezan.");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Value, Is.Null);
            Assert.That(result.Error, Is.EqualTo("Naziv je obavezan."));
        });
    }
}
