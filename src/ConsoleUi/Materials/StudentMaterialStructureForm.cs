using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz strukture fascikli i materijala za studenta, sa otvaranjem materijala
/// (ST-010, struktura za studenta).
/// Fascikle su na početku zatvorene; fascikle i materijali imaju redne brojeve. Broj fascikle
/// je otvara ili zatvara, a broj materijala prikazuje njegove detalje.
/// Ovo je prezentacija, ne bezbednosna kontrola: šta student sme da vidi određuju
/// <see cref="GetMaterialStructureForStudentHandler"/>, a za otvoreni materijal
/// <see cref="GetMaterialDetailsHandler"/> preko <see cref="MaterialDetailsView"/>.
/// </summary>
public sealed class StudentMaterialStructureForm
{
    public const string EmptyStateMessage = "  (nema fascikli ni materijala)";

    private readonly GetMaterialStructureForStudentHandler _handler;
    private readonly MaterialDetailsView _detailsView;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public StudentMaterialStructureForm(
        GetMaterialStructureForStudentHandler handler,
        MaterialDetailsView detailsView,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _detailsView = detailsView;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Prikazuje strukturu dok korisnik ne unese prazan red. Posle otvaranja materijala struktura
    /// se ponovo učitava, pa se materijal povučen u međuvremenu više ne prikazuje.
    /// Vraća rezultat poslednjeg učitavanja: prazna struktura je uspeh, a kod neuspeha se ispisuje razlog.
    /// </summary>
    public async Task<MaterialResult<MaterialFolderNode>> RunAsync(
        Guid requestingUserId,
        Guid courseOfferingId,
        CancellationToken cancellationToken = default)
    {
        var openFolders = new HashSet<Guid>();

        while (true)
        {
            var result = await _handler.HandleAsync(
                new GetMaterialStructureForStudentQuery(requestingUserId, courseOfferingId),
                cancellationToken);

            if (result.IsFailure)
            {
                _output.WriteLine($"Struktura materijala nije dostupna: {result.Error.Message}");
                return result;
            }

            if (result.Value.IsEmpty)
            {
                _output.WriteLine("Struktura materijala:");
                _output.WriteLine(EmptyStateMessage);
                return result;
            }

            var chosenMaterial = BrowseUntilMaterial(result.Value, openFolders);
            if (chosenMaterial.IsFailure)
                return result;

            // Ishod, i neuspeh, ispisuje prikaz detalja.
            _output.WriteLine();
            await _detailsView.ShowAsync(requestingUserId, chosenMaterial.Value, cancellationToken);
            _output.WriteLine();
        }
    }

    /// <summary>
    /// Otvara i zatvara fascikle dok korisnik ne izabere materijal i vraća njegov identifikator.
    /// Kraj pregleda je neuspeh <c>izbor.nije_unet</c>.
    /// </summary>
    private MaterialResult<Guid> BrowseUntilMaterial(MaterialFolderNode root, HashSet<Guid> openFolders)
    {
        while (true)
        {
            // Redni brojevi važe samo za stavke koje su trenutno na ekranu.
            var shownEntries = new List<Entry>();
            _output.WriteLine("Struktura materijala:");
            WriteContent(root, "  ", openFolders, shownEntries);

            _output.Write("Redni broj fascikle ili materijala za otvaranje (Enter = kraj): ");
            var choice = _input.ReadLine();
            if (string.IsNullOrWhiteSpace(choice))
            {
                return MaterialResult<Guid>.Failure(
                    "izbor.nije_unet", "Pregled strukture je završen.", Guid.Empty);
            }

            if (!int.TryParse(choice.Trim(), out var number) || number < 1 || number > shownEntries.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            var selected = shownEntries[number - 1];
            if (!selected.IsFolder)
                return MaterialResult<Guid>.Success(selected.Id);

            if (!openFolders.Remove(selected.Id))
                openFolders.Add(selected.Id);
        }
    }

    private void WriteContent(
        MaterialFolderNode node,
        string indent,
        HashSet<Guid> openFolders,
        List<Entry> shownEntries)
    {
        foreach (var folder in node.Folders)
        {
            var isOpen = openFolders.Contains(folder.Id);
            shownEntries.Add(new Entry(folder.Id, isFolder: true));
            _output.WriteLine($"{indent}{shownEntries.Count}. [{(isOpen ? '-' : '+')}] {folder.Name}");

            if (!isOpen)
                continue;

            // Fascikla samo sa nacrtima i povučenim materijalima izgleda isto kao prazna.
            if (folder.IsEmpty)
                _output.WriteLine($"{indent}    (prazna fascikla)");

            WriteContent(folder, indent + "    ", openFolders, shownEntries);
        }

        foreach (var material in node.Materials)
        {
            shownEntries.Add(new Entry(material.Id, isFolder: false));
            _output.WriteLine($"{indent}{shownEntries.Count}. {material.Name}");
        }
    }

    /// <summary>Stavka na ekranu kojoj odgovara redni broj: fascikla ili materijal.</summary>
    private sealed class Entry
    {
        public Entry(Guid id, bool isFolder)
        {
            Id = id;
            IsFolder = isFolder;
        }

        public Guid Id { get; }
        public bool IsFolder { get; }
    }
}
