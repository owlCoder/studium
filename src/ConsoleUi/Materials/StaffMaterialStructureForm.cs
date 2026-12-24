using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolni prikaz strukture fascikli i materijala za nastavnika (ST-010, US-04).
/// Fascikle su na početku zatvorene; unos rednog broja otvara ili zatvara fasciklu,
/// a „n” i redni broj pravi novu podfasciklu u njoj (US-02).
/// Uz materijal stoji oznaka stanja (nacrt, objavljen, povučen).
/// Prazna struktura i greška pri učitavanju imaju različite poruke.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo proverava
/// <see cref="GetMaterialStructureForStaffHandler"/>, a unos i kreiranje podfascikle vodi
/// <see cref="CreateMaterialFolderForm"/>.
/// </summary>
public sealed class StaffMaterialStructureForm
{
    public const string EmptyStateMessage = "  (nema fascikli ni materijala)";

    private const string NewSubfolderOption = "n";

    private readonly GetMaterialStructureForStaffHandler _handler;
    private readonly CreateMaterialFolderForm _createFolderForm;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public StaffMaterialStructureForm(
        GetMaterialStructureForStaffHandler handler,
        CreateMaterialFolderForm createFolderForm,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _createFolderForm = createFolderForm;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Prikazuje strukturu dok korisnik ne unese prazan red. Posle kreiranja podfascikle
    /// struktura se ponovo učitava. Vraća rezultat poslednjeg učitavanja:
    /// prazna struktura je uspeh, a kod neuspeha se ispisuje razlog.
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

            var parent = BrowseUntilNewSubfolder(result.Value, openFolders);
            if (parent.IsFailure)
                return result;

            var created = await _createFolderForm.RunInFolderAsync(
                requestingUserId, courseOfferingId, parent.Value, cancellationToken);

            // Nadređena fascikla se otvara da bi se nova podfascikla odmah videla.
            if (created.IsSuccess)
                openFolders.Add(parent.Value.Id);
        }
    }

    /// <summary>
    /// Otvara i zatvara fascikle dok korisnik ne izabere fasciklu za novu podfasciklu.
    /// Kraj pregleda je neuspeh <c>izbor.nije_unet</c>.
    /// </summary>
    private MaterialResult<MaterialFolderNode> BrowseUntilNewSubfolder(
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
            _output.Write("Redni broj fascikle za otvaranje ili zatvaranje (Enter = kraj): ");
            var choice = _input.ReadLine();
            if (string.IsNullOrWhiteSpace(choice))
                return BrowsingEnded();

            choice = choice.Trim();
            var isNewSubfolder = choice.StartsWith(NewSubfolderOption, StringComparison.OrdinalIgnoreCase);
            var numberText = isNewSubfolder ? choice[NewSubfolderOption.Length..] : choice;

            if (!int.TryParse(numberText, out var number) || number < 1 || number > shownFolders.Count)
            {
                _output.WriteLine("Neispravan izbor.");
                continue;
            }

            var selected = shownFolders[number - 1];
            if (isNewSubfolder)
                return MaterialResult<MaterialFolderNode>.Success(selected);

            if (!openFolders.Remove(selected.Id))
                openFolders.Add(selected.Id);
        }
    }

    private static MaterialResult<MaterialFolderNode> BrowsingEnded() =>
        MaterialResult<MaterialFolderNode>.Failure(
            "izbor.nije_unet", "Pregled strukture je završen.", MaterialFolderNode.Empty);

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
}
