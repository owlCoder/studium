using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz strukture fascikli i materijala za nastavnika (ST-010, US-04).
/// Fascikle su na početku zatvorene; fascikle i materijali imaju redne brojeve. Broj fascikle je
/// otvara ili zatvara, a slovo ispred broja bira radnju: „g” ili „d” pomera fasciklu ili materijal
/// gore ili dole (US-09), „p” premešta fasciklu sa sadržajem (US-08) ili materijal (US-06),
/// „n” pravi novu podfasciklu (US-02), „i” preimenuje fasciklu (US-03), a „u” je uklanja (US-10).
/// Uz materijal stoji oznaka stanja (nacrt, objavljen, povučen).
/// Prazna struktura i greška pri učitavanju imaju različite poruke.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo proverava
/// <see cref="GetMaterialStructureForStaffHandler"/>, a izabranu radnju izvršava
/// <see cref="StaffMaterialStructureActions"/>.
/// </summary>
public sealed class StaffMaterialStructureForm
{
    public const string EmptyStateMessage = "  (nema fascikli ni materijala)";
    public const string FolderOnlyMessage =
        "Izabran je materijal. Otvaranje, „n”, „i” i „u” važe samo za fascikle; materijal se pomera sa „g” i „d”, a premešta sa „p”.";

    private readonly GetMaterialStructureForStaffHandler _handler;
    private readonly StaffMaterialStructureActions _actions;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public StaffMaterialStructureForm(
        GetMaterialStructureForStaffHandler handler,
        StaffMaterialStructureActions actions,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _actions = actions;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Prikazuje strukturu dok korisnik ne unese prazan red. Posle svake radnje (i kada ne uspe ili
    /// korisnik odustane) struktura se ponovo učitava.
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
                new GetMaterialStructureForStaffQuery(requestingUserId, courseOfferingId),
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

            var choice = BrowseUntilAction(result.Value, openFolders);
            if (choice.IsFailure)
                return result;

            // Ishod ispisuje forma radnje; ponovno učitavanje prikazuje stvarno stanje.
            await _actions.RunAsync(
                requestingUserId, courseOfferingId, choice.Value, result.Value, openFolders, cancellationToken);
        }
    }

    /// <summary>
    /// Otvara i zatvara fascikle dok korisnik ne izabere radnju nad fasciklom ili materijalom.
    /// Radnja koja za materijal ne postoji ispisuje poruku i ponavlja pitanje.
    /// Kraj pregleda je neuspeh <c>izbor.nije_unet</c>.
    /// </summary>
    private MaterialResult<StaffMaterialStructureChoice> BrowseUntilAction(
        MaterialFolderNode root,
        HashSet<Guid> openFolders)
    {
        while (true)
        {
            // Redni brojevi važe samo za stavke koje su trenutno na ekranu.
            var shownEntries = new List<StaffMaterialStructureEntry>();
            _output.WriteLine("Struktura materijala:");
            WriteContent(root, "  ", openFolders, shownEntries);

            _output.WriteLine("Promena redosleda: „g” (gore) ili „d” (dole) i redni broj fascikle ili materijala, na primer „g 2”.");
            _output.WriteLine("Premeštanje: „p” i redni broj fascikle ili materijala, na primer „p 1”.");
            _output.WriteLine("Nova podfascikla: „n” i redni broj fascikle, na primer „n 1”.");
            _output.WriteLine("Preimenovanje fascikle: „i” i redni broj fascikle, na primer „i 1”.");
            _output.WriteLine("Uklanjanje fascikle: „u” i redni broj fascikle, na primer „u 1”.");
            _output.Write("Redni broj fascikle za otvaranje ili zatvaranje (Enter = kraj): ");
            var input = _input.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                return MaterialResult<StaffMaterialStructureChoice>.Failure(
                    "izbor.nije_unet", "Pregled strukture je završen.", StaffMaterialStructureChoice.Empty);
            }

            var (kind, numberText) = ParseChoice(input.Trim());

            if (!int.TryParse(numberText, out var number) || number < 1 || number > shownEntries.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            var choice = new StaffMaterialStructureChoice(shownEntries[number - 1], kind);
            if (!StaffMaterialStructureActions.IsAvailable(choice))
            {
                _output.WriteLine(FolderOnlyMessage);
                continue;
            }

            if (kind != StaffMaterialStructureActionKind.Toggle)
                return MaterialResult<StaffMaterialStructureChoice>.Success(choice);

            if (!openFolders.Remove(choice.Entry.Id))
                openFolders.Add(choice.Entry.Id);
        }
    }

    // Oznaka radnje je jedno slovo ispred rednog broja; bez nje se fascikla otvara ili zatvara.
    private static (StaffMaterialStructureActionKind Kind, string NumberText) ParseChoice(string choice) =>
        char.ToLowerInvariant(choice[0]) switch
        {
            'n' => (StaffMaterialStructureActionKind.NewSubfolder, choice[1..]),
            'i' => (StaffMaterialStructureActionKind.Rename, choice[1..]),
            'u' => (StaffMaterialStructureActionKind.Remove, choice[1..]),
            'g' => (StaffMaterialStructureActionKind.MoveUp, choice[1..]),
            'd' => (StaffMaterialStructureActionKind.MoveDown, choice[1..]),
            'p' => (StaffMaterialStructureActionKind.MoveTo, choice[1..]),
            _ => (StaffMaterialStructureActionKind.Toggle, choice)
        };

    private void WriteContent(
        MaterialFolderNode node,
        string indent,
        HashSet<Guid> openFolders,
        List<StaffMaterialStructureEntry> shownEntries)
    {
        foreach (var folder in node.Folders)
        {
            var isOpen = openFolders.Contains(folder.Id);
            shownEntries.Add(StaffMaterialStructureEntry.ForFolder(folder));
            _output.WriteLine($"{indent}{shownEntries.Count}. [{(isOpen ? '-' : '+')}] {folder.Name}");

            if (!isOpen)
                continue;

            if (folder.IsEmpty)
                _output.WriteLine($"{indent}    (prazna fascikla)");

            WriteContent(folder, indent + "    ", openFolders, shownEntries);
        }

        foreach (var material in node.Materials)
        {
            shownEntries.Add(StaffMaterialStructureEntry.ForMaterial(material));
            _output.WriteLine(
                $"{indent}{shownEntries.Count}. {material.Name} — {StaffMaterialListForm.StateLabel(material.PublicationState)}");
        }
    }
}
