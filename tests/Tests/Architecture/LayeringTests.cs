using Application.Contributions;
using Domain.Models;
using Infrastructure.Contributions;
using NUnit.Framework;

namespace Tests.Architecture;

/// <summary>
/// Slojevi (po uzoru na referentni projekat Logger-Bloger): Domain ne zavisi ni od čega u projektu,
/// Application zavisi samo od Domain, Infrastructure ne zavisi od ulaznih slojeva (Api, ConsoleUi).
/// Provera ide preko referenciranih sklopova, pa pogađa i buduće prelaze granice.
/// </summary>
[TestFixture]
public sealed class LayeringTests
{
    private static string[] ProjectDependenciesOf(Type typeFromAssembly, params string[] candidates) =>
        typeFromAssembly.Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name ?? string.Empty)
            .Intersect(candidates)
            .ToArray();

    [Test]
    public void Domain_NemaProjektneZavisnosti()
    {
        var found = ProjectDependenciesOf(typeof(Contribution), "Application", "Infrastructure", "Api", "ConsoleUi");

        Assert.That(found, Is.Empty);
    }

    [Test]
    public void Application_NeZavisiOdInfrastruktureApiJaIKonzole()
    {
        var found = ProjectDependenciesOf(typeof(ContributionReadService), "Infrastructure", "Api", "ConsoleUi");

        Assert.That(found, Is.Empty);
    }

    [Test]
    public void Infrastructure_NeZavisiOdApiJaIKonzole()
    {
        var found = ProjectDependenciesOf(typeof(InMemoryContributionReader), "Api", "ConsoleUi");

        Assert.That(found, Is.Empty);
    }

    [Test]
    public void Projekti_ImajuRazdvojeneSlojeve()
    {
        Assert.Multiple(() =>
        {
            Assert.That(typeof(Contribution).Assembly, Is.Not.EqualTo(typeof(ContributionReadService).Assembly));
            Assert.That(typeof(ContributionReadService).Assembly, Is.Not.EqualTo(typeof(InMemoryContributionReader).Assembly));
        });
    }

    [Test]
    public void ContributionReadService_ZaviSiSamoOdApstrakcija()
    {
        var constructor = typeof(ContributionReadService).GetConstructors().Single();

        var parameterTypes = constructor.GetParameters().Select(parameter => parameter.ParameterType);

        Assert.That(parameterTypes, Has.All.Matches<Type>(type => type.IsInterface));
    }
}
