using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Models;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class EvidenceValidationTests
{
    [TestCase("https://github.com/tim/projekat/pull/1")]
    [TestCase("http://example.com/dokaz")]
    public void IsValid_IspravnaVeza_VracaTrue(string link)
    {
        var evidence = new Evidence { Link = link };

        Assert.That(evidence.IsValid(out string code), Is.True);
        Assert.That(code, Is.Empty);
    }

    [Test]
    public void IsValid_SamoDatoteka_VracaTrue()
    {
        var evidence = new Evidence { FilePath = "dokazi/pretraga.pdf" };

        Assert.That(evidence.IsValid(out _), Is.True);
    }

    [Test]
    public void IsValid_NiVezaNiDatoteka_VracaKodPrazanDokaz()
    {
        var evidence = new Evidence();

        Assert.That(evidence.IsValid(out string code), Is.False);
        Assert.That(code, Is.EqualTo(ContributionCreateErrors.EvidenceEmpty));
    }

    [Test]
    public void IsValid_SamoRazmaci_VracaKodPrazanDokaz()
    {
        var evidence = new Evidence { Link = "   ", FilePath = " " };

        Assert.That(evidence.IsValid(out string code), Is.False);
        Assert.That(code, Is.EqualTo(ContributionCreateErrors.EvidenceEmpty));
    }

    [Test]
    public void IsValid_IVezaIDatoteka_VracaKod()
    {
        var evidence = new Evidence { Link = "https://example.com", FilePath = "dokaz.pdf" };

        Assert.That(evidence.IsValid(out string code), Is.False);
        Assert.That(code, Is.EqualTo(ContributionCreateErrors.EvidenceLinkAndFile));
    }

    [TestCase("nije-adresa")]
    [TestCase("ftp://example.com/dokaz")]
    [TestCase("www.example.com")]
    public void IsValid_NeispravnaVeza_VracaKod(string link)
    {
        var evidence = new Evidence { Link = link };

        Assert.That(evidence.IsValid(out string code), Is.False);
        Assert.That(code, Is.EqualTo(ContributionCreateErrors.EvidenceInvalidLink));
    }
}

