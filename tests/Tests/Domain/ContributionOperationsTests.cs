using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Enums;
using Domain.Models;
using NUnit.Framework;

namespace Tests.Domain;

public class ContributionOperationsTests
{
    private static readonly Guid AuthorId = ContributionIds.Of(10);
    private static readonly Guid OtherStudentId = ContributionIds.Of(99);
    private static readonly Guid ReviewerId = ContributionIds.Of(1010);

    private ContributionOperations operations=null!;

    [SetUp]
    public void Setup()
    {
        operations = new ContributionOperations();
    }

    private Contribution CreateContribution()
    {
        return new Contribution( ContributionIds.Of(1),
                                 AuthorId,
                                 ContributionIds.Of(1),
                                 "Pocetni opis doprinosa",
                                  new List<Evidence>());
    }

    [Test]
    public void Update_WhenSubmitted_ReturnsFalse()
    {
        var contribution = CreateContribution();

        bool result = operations.UpdateContribution( contribution,
                                                     AuthorId,
                                                     "Novi opis",
                                                     new List<Evidence>(), out string error);

        Assert.That(result, Is.False);
        Assert.That(contribution.Status, Is.EqualTo(ContributionStatus.Podnet));
    }

    [Test]
    public void Update_WhenReturned_ReturnsTrue()
    {
        var contribution = CreateContribution();

        contribution.ReturnForSupplement(ReviewerId,  "Dopuniti opis", out _);

        bool result = operations.UpdateContribution( contribution,
                                                     AuthorId,
                                                     "Dopunjen opis",
                                                     new List<Evidence>(), out string error);

        Assert.That(result, Is.True);
        Assert.That(contribution.CurrentRevision.Description, Is.EqualTo("Dopunjen opis"));
        Assert.That(contribution.Status, Is.EqualTo(ContributionStatus.Podnet));
    }

    [Test]
    public void Update_ByAnotherStudent_ReturnsFalse()
    {
        var contribution = CreateContribution();

        contribution.ReturnForSupplement(ReviewerId, "Potrebna dopuna", out _);

        bool result = operations.UpdateContribution(  contribution,
                                                      OtherStudentId,
                                                      "Tudji opis",
                                                      new List<Evidence>(), out string error);

        Assert.That(result, Is.False);
    }

    [Test]
    public void Delete_WhenSubmitted_ReturnsFalse()
    {
        var contribution = CreateContribution();
        var list = new List<Contribution> { contribution };

        bool result = operations.DeleteContribution(  list,
                                                      contribution,
                                                      AuthorId,
                                                      out string error);

        Assert.That(result, Is.False);
        Assert.That(list.Count, Is.EqualTo(1));
    }

    [Test]
    public void Delete_WhenReturned_ReturnsTrue()
    {
        var contribution = CreateContribution();
        var list = new List<Contribution> { contribution };

        contribution.ReturnForSupplement(ReviewerId, "Potrebna dopuna", out _);

        bool result = operations.DeleteContribution( list,
                                                     contribution,
                                                     AuthorId,
                                                     out string error);

        Assert.That(result, Is.True);
        Assert.That(list.Count, Is.EqualTo(0));
    }

    [Test]
    public void Delete_ByAnotherStudent_ReturnsFalse()
    {
        var contribution = CreateContribution();
        var list = new List<Contribution> { contribution };

        contribution.ReturnForSupplement(ReviewerId, "Potrebna dopuna", out _);

        bool result = operations.DeleteContribution( list,
                                                     contribution,
                                                     OtherStudentId,
                                                     out string error);

        Assert.That(result, Is.False);
        Assert.That(list.Count, Is.EqualTo(1));
    }

    [Test]
    public void Delete_WhenNotInList_ReturnsFalse()
    {
        var contribution = CreateContribution();
        var list = new List<Contribution>();

        contribution.ReturnForSupplement(ReviewerId, "Potrebna dopuna", out _);

        bool result = operations.DeleteContribution( list,
                                                     contribution,
                                                     AuthorId,
                                                     out string error);

        Assert.That(result, Is.False);
    }
}
