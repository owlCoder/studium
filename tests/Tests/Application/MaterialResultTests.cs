using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Materials;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public sealed class MaterialResultTests
{
    [Test]
    public void Success_CarriesValueAndEmptyError()
    {
        var value = "materijal-1";
        var result = MaterialResult<string>.Success(value);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.IsFailure, Is.False);
            Assert.That(result.Value, Is.EqualTo(value));
            Assert.That(result.Error, Is.Not.Null);
            Assert.That(result.Error.Code, Is.Empty);
            Assert.That(result.Error.Message, Is.Empty);
        });
    }

    [Test]
    public void Failure_CarriesErrorAndFallback()
    {
        var fallback = new List<string>();
        var result = MaterialResult<List<string>>.Failure("prilog.nije_pronadjen", "Prilog ne postoji.", fallback);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("prilog.nije_pronadjen"));
            Assert.That(result.Error.Message, Is.EqualTo("Prilog ne postoji."));
            Assert.That(result.Value, Is.SameAs(fallback));
        });
    }

    [Test]
    public void Failure_WithUnitFallback_ValueAndErrorAreNeverNull()
    {
        var result = MaterialResult<Unit>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Unit());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Value, Is.Not.Null);
            Assert.That(result.Error, Is.Not.Null);
        });
    }

    [Test]
    public void NonGeneric_Success_HasEmptyError()
    {
        var result = MaterialResult.Success();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.IsFailure, Is.False);
            Assert.That(result.Error.Code, Is.Empty);
            Assert.That(result.Error.Message, Is.Empty);
        });
    }

    [Test]
    public void NonGeneric_Failure_CarriesError()
    {
        var result = MaterialResult.Failure("materijal.pristup_odbijen", "Samo nastavno osoblje izvodjenja moze uklanjati priloge materijala.");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
            Assert.That(result.Error.Message, Does.StartWith("Samo nastavno osoblje"));
        });
    }

    [Test]
    public void Error_DefaultConstructor_IsEmptyNotNull()
    {
        var error = new MaterialError();

        Assert.Multiple(() =>
        {
            Assert.That(error.Code, Is.Not.Null.And.Empty);
            Assert.That(error.Message, Is.Not.Null.And.Empty);
        });
    }
}
