using Domain.Common;
using NUnit.Framework;

namespace Tests.Domain.Common;

[TestFixture]
public sealed class ResultTests
{
    [Test]
    public void Ok_WhenCreated_IsSuccessWithEmptyError()
    {
        // Act
        var result = Result.Ok();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Error, Is.Empty);
        });
    }

    [Test]
    public void Fail_WhenCreated_CarriesErrorCode()
    {
        // Act
        var result = Result.Fail("StudentRequired");

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Error, Is.EqualTo("StudentRequired"));
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Fail_WhenCodeIsBlank_UsesUnknownError(string code)
    {
        // Act
        var result = Result.Fail(code);

        // Assert
        Assert.That(result.Error, Is.EqualTo("UnknownError"));
    }

    [Test]
    public void GenericOk_WhenCreated_CarriesValue()
    {
        // Act
        var result = Result<string>.Ok("ERS");

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value, Is.EqualTo("ERS"));
            Assert.That(result.Error, Is.Empty);
        });
    }

    [Test]
    public void GenericFail_WhenCreated_CarriesFallbackValueInsteadOfNull()
    {
        // Act
        var result = Result<IReadOnlyList<int>>.Fail("StudentRequired", Array.Empty<int>());

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Success, Is.False);
            Assert.That(result.Error, Is.EqualTo("StudentRequired"));
            Assert.That(result.Value, Is.Empty);
        });
    }
}
