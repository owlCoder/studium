using Application.Access;
using Application.Search;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-018: pretraga bez izvora (null) ne puca, nego vraća prazan rezultat.
/// </summary>
[TestFixture]
public sealed class SearchContentHandlerNullSourcesTests
{
    [Test]
    public async Task HandleAsync_NullSources_ReturnsEmptyResult()
    {
        // Arrange
        var access = new Mock<IContentAccessPolicy>();
        var handler = new SearchContentHandler(null!, access.Object);
        var student = new UserContext(Guid.NewGuid(), UserRole.Student);

        // Act
        var result = await handler.HandleAsync(new SearchContentRequest(student, "kolokvijum"));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Items, Is.Empty);
            Assert.That(result.TotalCount, Is.EqualTo(0));
        });
    }
}
