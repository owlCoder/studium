using Domain.Results;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class StructuredResultTests
{
    [TestCase(null, "Poruka")]
    [TestCase(" ", "Poruka")]
    [TestCase("Code", null)]
    [TestCase("Code", " ")]
    public void Failure_WithInvalidError_StillReturnsFailure(string? code, string? message)
    {
        AssertInvalidError(new Error(code!, message!));
    }

    [Test]
    public void Failure_WithNullError_StillReturnsFailure()
    {
        AssertInvalidError(null);
    }

    [Test]
    public void Success_WithNullValue_ReturnsFailure()
    {
        var result = Result<string>.Success(null!);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Value, Is.Null);
        Assert.That(result.Error?.Code, Is.EqualTo("MissingResultValue"));
        Assert.That(result.Error?.Message, Is.Not.Empty);
    }

    [Test]
    public void Factories_PreserveValidValueAndError()
    {
        var error = new Error("Rejected", "Zahtev je odbijen.");
        var success = Result<int>.Success(0);
        var failure = Result<string>.Failure(error);

        Assert.That(Result.Success().IsSuccess, Is.True);
        Assert.That(success.IsSuccess, Is.True);
        Assert.That(success.Value, Is.Zero);
        Assert.That(success.Error, Is.Null);
        Assert.That(Result.Failure(error).Error, Is.SameAs(error));
        Assert.That(failure.IsSuccess, Is.False);
        Assert.That(failure.Error, Is.SameAs(error));
        Assert.That(failure.Value, Is.Null);
    }

    private static void AssertInvalidError(Error? error)
    {
        var result = Result.Failure(error);
        var genericResult = Result<string>.Failure(error);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("MissingResultError"));
        Assert.That(result.Error?.Message, Is.Not.Empty);
        Assert.That(genericResult.IsSuccess, Is.False);
        Assert.That(genericResult.Error, Is.EqualTo(result.Error));
        Assert.That(genericResult.Value, Is.Null);
    }
}
