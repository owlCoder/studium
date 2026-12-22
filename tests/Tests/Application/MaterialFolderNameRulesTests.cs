using Application.Materials;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// Pravilo o obaveznom nazivu fascikle (ST-010), zajedničko za kreiranje i preimenovanje.
/// </summary>
[TestFixture]
public sealed class MaterialFolderNameRulesTests
{
    [TestCase("A")]
    [TestCase("Vežbe")]
    [TestCase("  Vežbe  ")]
    public void Validate_NameWithVisibleCharacters_Succeeds(string name)
    {
        Assert.That(MaterialFolderNameRules.Validate(name).IsSuccess, Is.True);
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t\n")]
    [TestCase(null)]
    public void Validate_BlankOrMissingName_FailsWithRequiredMessage(string? name)
    {
        var result = MaterialFolderNameRules.Validate(name);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.validacija"));
            Assert.That(result.Error.Message, Is.EqualTo("Naziv fascikle je obavezan."));
        });
    }
}
