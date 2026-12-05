using Domain.Models;
using Infrastructure.Demo;

namespace Infrastructure.Contributions;

/// <summary>
/// Demo podaci za ST-026. Autori i nastavnik su isti korisnici kao u <see cref="DemoData"/>
/// (demo student, demo nastavnik), pa se mogu videti sa demo sesijama u Development okruženju.
/// </summary>
public static class DemoContributions
{
    // Isti ID-evi izvođenja kao u DemoData (ERS i OIB, 2026/27).
    public static readonly Guid ErsOfferingId = Guid.Parse("33333333-0000-0000-0000-000000000001");
    public static readonly Guid OibOfferingId = Guid.Parse("33333333-0000-0000-0000-000000000002");

    public static readonly Guid DemoStudentId = DemoData.DemoStudentId;
    public static readonly Guid OtherStudentId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000009");

    // Zaduženja (ST-025 još nije u main-u, pa su ID-evi fiksni, samo za demo).
    public static readonly Guid TaskSearchCourses = Guid.Parse("bbbb0001-0000-0000-0000-000000000001");
    public static readonly Guid TaskEnterTasks = Guid.Parse("bbbb0002-0000-0000-0000-000000000002");
    public static readonly Guid TaskDisplay = Guid.Parse("bbbb0003-0000-0000-0000-000000000003");
    public static readonly Guid TaskTests = Guid.Parse("bbbb0004-0000-0000-0000-000000000004");

    public static readonly Guid PhaseOne = Guid.Parse("cccc0001-0000-0000-0000-000000000001");
    public static readonly Guid PhaseTwo = Guid.Parse("cccc0002-0000-0000-0000-000000000002");

    public static InMemoryContributionReader Create()
    {
        var reader = new InMemoryContributionReader();

        // 1) Podnet, sa vezom kao dokazom
        reader.Add(new Contribution(TaskSearchCourses, DemoStudentId, PhaseOne,
            "Uradjena pretraga predmeta.",
            new[] { new Evidence { Link = "https://github.com/owlCoder/studium/pull/1" } }));

        // 2) Tudji doprinos (drugi autor)
        reader.Add(new Contribution(TaskEnterTasks, OtherStudentId, PhaseOne,
            "Uradjen unos zaduzenja.",
            new[] { new Evidence { FilePath = "dokazi/unos-zaduzenja.pdf" } }));

        // 3) Vracen na dopunu pa dopunjen: pokazuje istoriju revizija
        var c3 = new Contribution(TaskDisplay, DemoStudentId, PhaseTwo,
            "Radio na prikazu.",
            Array.Empty<Evidence>());
        c3.ReturnForSupplement(DemoData.DemoTeacherId, "Dopuni opis konkretnim zadacima.", out _);
        c3.Supplement(DemoStudentId, "Radio na prikazu liste i detalja doprinosa.",
            new[] { new Evidence { Link = "https://example.com/dokaz" } }, out _);
        reader.Add(c3);

        // 4) Vracen na dopunu, jos nije dopunjen (izvođenje OIB)
        var c4 = new Contribution(TaskTests, DemoStudentId, PhaseTwo, "Testovi.", Array.Empty<Evidence>());
        c4.ReturnForSupplement(DemoData.DemoTeacherId, "Priloži dokaz.", out _);
        reader.Add(c4);

        return reader;
    }

    /// <summary>Privremena veza zaduženja i izvođenja za demo doprinose (do integracije ST-025).</summary>
    public static InMemoryContributionOfferingReader CreateOfferingReader()
    {
        var offerings = new InMemoryContributionOfferingReader();
        offerings.Link(TaskSearchCourses, ErsOfferingId);
        offerings.Link(TaskEnterTasks, ErsOfferingId);
        offerings.Link(TaskDisplay, ErsOfferingId);
        offerings.Link(TaskTests, OibOfferingId);
        return offerings;
    }
}
