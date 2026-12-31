using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz strukture fascikli i materijala za nastavnika (ST-010, US-04).
/// Fascikle su na početku zatvorene; unos rednog broja otvara ili zatvara fasciklu,
/// „n” i redni broj pravi novu podfasciklu u njoj (US-02), „g” ili „d” i redni broj
/// pomera fasciklu gore ili dole (US-09), „p” i redni broj premešta fasciklu sa sadržajem (US-08),
/// a „u” i redni broj uklanja tu fasciklu (US-10).
/// Uz materijal stoji oznaka stanja (nacrt, objavljen, povučen).
/// Prazna struktura i greška pri učitavanju imaju različite poruke.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo proverava
/// <see cref="GetMaterialStructureForStaffHandler"/>, unos i kreiranje podfascikle vodi
/// <see cref="CreateMaterialFolderForm"/>, pomeranje <see cref="ReorderMaterialFolderForm"/>,
/// izbor odredišta i premeštanje <see cref="MoveMaterialFolderForm"/>,
/// a potvrdu i uklanjanje <see cref="RemoveMaterialFolderForm"/>.
/// </summary>
public sealed class StaffMaterialStructureForm
{
    public const string EmptyStateMessage = "  (nema fascikli ni materijala)";

    private readonly GetMaterialStructureForStaffHandler _handler;
    private readonly CreateMaterialFolderForm _createFolderForm;
    private readonly RemoveMaterialFolderForm _removeFolderForm;
    private readonly ReorderMaterialFolderForm _reorderFolderForm;
    private readonly MoveMaterialFolderForm _moveFolderForm;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public StaffMaterialStructureForm(
        GetMaterialStructureForStaffHandler handler,
        CreateMaterialFolderForm createFolderForm,
        RemoveMaterialFolderForm removeFolderForm,
        ReorderMaterialFolderForm reorderFolderForm,
        MoveMaterialFolderForm moveFolderForm,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _createFolderForm = createFolderForm;
        _removeFolderForm = removeFolderForm;
        _reorderFolderForm = reorderFolderForm;
        _moveFolderForm = moveFolderForm;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Prikazuje strukturu dok korisnik ne unese prazan red. Posle kreiranja podfascikle,
    /// pomeranja, premeštanja ili uklanjanja fascikle (i kada radnja ne uspe ili korisnik odustane) struktura se ponovo učitava.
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

            var folder = choice.Value.Folder;

            // Ishod ispisuje forma radnje; ponovno učitavanje prikazuje stvarno stanje.
            switch (choice.Value.Kind)
            {
                case FolderActionKind.Remove:
                    await _removeFolderForm.RunAsync(requestingUserId, folder, cancellationToken);
                    break;

                case FolderActionKind.MoveUp:
                    await _reorderFolderForm.RunAsync(
                        requestingUserId, folder, ReorderDirection.Up, cancellationToken);
                    break;

                case FolderActionKind.MoveDown:
                    await _reorderFolderForm.RunAsync(
                        requestingUserId, folder, ReorderDirection.Down, cancellationToken);
                    break;

                case FolderActionKind.MoveTo:
                    var moved = await _moveFolderForm.RunAsync(
                        requestingUserId, folder, result.Value, cancellationToken);

                    // Odredište se otvara da bi se premeštena fascikla odmah videla.
                    if (moved.IsSuccess)
                        openFolders.Add(moved.Value);
                    break;

                case FolderActionKind.NewSubfolder:
                    var created = await _createFolderForm.RunInFolderAsync(
                        requestingUserId, courseOfferingId, folder, cancellationToken);

                    // Nadređena fascikla se otvara da bi se nova podfascikla odmah videla.
                    if (created.IsSuccess)
                        openFolders.Add(folder.Id);
                    break;
            }
        }
    }

    /// <summary>
    /// Otvara i zatvara fascikle dok korisnik ne izabere fasciklu za novu podfasciklu,
    /// za pomeranje gore ili dole, za premeštanje ili za uklanjanje.
    /// Kraj pregleda je neuspeh <c>izbor.nije_unet</c>.
    /// </summary>
    private MaterialResult<FolderAction> BrowseUntilAction(
        MaterialFolderNode root,
        HashSet<Guid> openFolders)
    {
        while (true)
        {
            // Redni brojevi važe samo za fascikle koje su trenutno na ekranu.
            var shownFolders = new List<MaterialFolderNode>();
            _output.WriteLine("Struktura materijala:");
            WriteContent(root, "  ", openFolders, shownFolders);

            if (shownFolders.Count == 0)
                return BrowsingEnded();

            _output.WriteLine("Nova podfascikla: „n” i redni broj fascikle, na primer „n 1”.");
            _output.WriteLine("Uklanjanje fascikle: „u” i redni broj fascikle, na primer „u 1”.");
            _output.WriteLine("Promena redosleda: „g” (gore) ili „d” (dole) i redni broj fascikle, na primer „g 2”.");
            _output.WriteLine("Premeštanje fascikle: „p” i redni broj fascikle, na primer „p 1”.");
            _output.Write("Redni broj fascikle za otvaranje ili zatvaranje (Enter = kraj): ");
            var choice = _input.ReadLine();
            if (string.IsNullOrWhiteSpace(choice))
                return BrowsingEnded();

            var (kind, numberText) = ParseChoice(choice.Trim());

            if (!int.TryParse(numberText, out var number) || number < 1 || number > shownFolders.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            var selected = shownFolders[number - 1];
            if (kind != FolderActionKind.Toggle)
                return MaterialResult<FolderAction>.Success(new FolderAction(selected, kind));

            if (!openFolders.Remove(selected.Id))
                openFolders.Add(selected.Id);
        }
    }

    // Oznaka radnje je jedno slovo ispred rednog broja; bez nje se fascikla otvara ili zatvara.
    private static (FolderActionKind Kind, string NumberText) ParseChoice(string choice) =>
        char.ToLowerInvariant(choice[0]) switch
        {
            'n' => (FolderActionKind.NewSubfolder, choice[1..]),
            'u' => (FolderActionKind.Remove, choice[1..]),
            'g' => (FolderActionKind.MoveUp, choice[1..]),
            'd' => (FolderActionKind.MoveDown, choice[1..]),
            'p' => (FolderActionKind.MoveTo, choice[1..]),
            _ => (FolderActionKind.Toggle, choice)
        };

    private static MaterialResult<FolderAction> BrowsingEnded() =>
        MaterialResult<FolderAction>.Failure(
            "izbor.nije_unet", "Pregled strukture je završen.", FolderAction.Empty);

    private void WriteContent(
        MaterialFolderNode node,
        string indent,
        HashSet<Guid> openFolders,
        List<MaterialFolderNode> shownFolders)
    {
        foreach (var folder in node.Folders)
        {
            var isOpen = openFolders.Contains(folder.Id);
            shownFolders.Add(folder);
            _output.WriteLine($"{indent}{shownFolders.Count}. [{(isOpen ? '-' : '+')}] {folder.Name}");

            if (!isOpen)
                continue;

            if (folder.IsEmpty)
                _output.WriteLine($"{indent}    (prazna fascikla)");

            WriteContent(folder, indent + "    ", openFolders, shownFolders);
        }

        foreach (var material in node.Materials)
        {
            _output.WriteLine(
                $"{indent}- {material.Name} — {StaffMaterialListForm.StateLabel(material.PublicationState)}");
        }
    }

    private enum FolderActionKind
    {
        Toggle,
        NewSubfolder,
        Remove,
        MoveUp,
        MoveDown,
        MoveTo
    }

    /// <summary>Izabrana fascikla i radnja nad njom.</summary>
    private sealed class FolderAction
    {
        public FolderAction(MaterialFolderNode folder, FolderActionKind kind)
        {
            Folder = folder;
            Kind = kind;
        }

        // Prazan izbor koji rezultat nosi kod neuspeha (ADR-0005).
        public static readonly FolderAction Empty = new(MaterialFolderNode.Empty, FolderActionKind.Toggle);

        public MaterialFolderNode Folder { get; }
        public FolderActionKind Kind { get; }
    }
}
