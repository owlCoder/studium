using Domain.Assignments;
using Infrastructure.Search;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// US-13: lista zadataka za pretragu vraća sačuvane zadatke i nikad ne pada.
/// </summary>
[TestFixture]
public sealed class InMemoryAssignmentListReaderTests
{
    [Test]
    public async Task ListAsync_ReturnsAllAssignments()
    {
        var first = Assignment.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), "Prvi zadatak", null, null, null).Value!;
        var second = Assignment.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), "Drugi zadatak", null, null, null).Value!;
        var reader = new InMemoryAssignmentListReader(new[] { first, second });

        var result = await reader.ListAsync();

        Assert.That(result, Is.EquivalentTo(new[] { first, second }));
    }

    [Test]
    public async Task ListAsync_NullData_ReturnsEmpty()
    {
        var reader = new InMemoryAssignmentListReader(null);

        var result = await reader.ListAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task ListAsync_SkipsNullItems()
    {
        var only = Assignment.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), "Jedini zadatak", null, null, null).Value!;
        var reader = new InMemoryAssignmentListReader(new Assignment?[] { null, only });

        var result = await reader.ListAsync();

        Assert.That(result, Is.EqualTo(new[] { only }));
    }
}
