using Domain.Common;
using NUnit.Framework;

namespace Tests.Domain.Common;

[TestFixture]
public sealed class ResultFallbackTests
{
    [Test]
    public void GenericFailure_WithFallback_CarriesErrorAndFallbackInsteadOfNull()
    {
        // Act
        var result = Result<IReadOnlyList<int>>.Failure("StudentRequired", Array.Empty<int>());

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo("StudentRequired"));
            Assert.That(result.Value, Is.Not.Null);
            Assert.That(result.Value, Is.Empty);
        });
    }

    [Test]
    public void GenericSuccess_WhenCreated_CarriesValueAndEmptyError()
    {
        // Act
        var result = Result<string>.Success("ERS");

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.EqualTo("ERS"));
            Assert.That(result.Error, Is.Empty);
        });
    }
}
