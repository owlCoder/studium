using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna akcija „Ukloni“ sa potvrdom za prilog ili spoljnu vezu materijala (ST-009, US-07, tačka 3).
/// Prikazuje numerisanu listu priloga i veza; nastavnik bira broj, a forma traži izričitu potvrdu.
/// Podrazumevani odgovor je „ne“, pa prazan unos, kraj ulaza ili bilo šta osim „d“/„da“ otkazuje
/// uklanjanje bez promene (isti obrazac kao <see cref="WithdrawMaterialForm"/>).
/// Podatke čita samo preko <see cref="GetMaterialForStaffHandler"/>, pa korisnik koji nije nastavno
/// osoblje izvođenja ne vidi ni naziv materijala, ni priloge, ni veze.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo uklanjanja (nastavno osoblje izvođenja,
/// ST-005) i pripadnost priloga ili veze materijalu proveravaju
/// <see cref="RemoveMaterialAttachmentHandler"/> i <see cref="RemoveMaterialExternalLinkHandler"/>.
/// </summary>
public sealed class RemoveMaterialSourceForm
{
    private readonly GetMaterialForStaffHandler _getMaterial;
    private readonly RemoveMaterialAttachmentHandler _removeAttachment;
    private readonly RemoveMaterialExternalLinkHandler _removeLink;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public RemoveMaterialSourceForm(
        GetMaterialForStaffHandler getMaterial,
        RemoveMaterialAttachmentHandler removeAttachment,
        RemoveMaterialExternalLinkHandler removeLink,
        TextReader input,
        TextWriter output)
    {
        _getMaterial = getMaterial;
        _removeAttachment = removeAttachment;
        _removeLink = removeLink;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća <c>true</c> samo ako je izabrani prilog ili veza uklonjena.
    /// </summary>
    public async Task<bool> RunAsync(
        Guid requestingUserId,
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        var query = new GetMaterialForStaffQuery(requestingUserId, materialId);
        var material = await _getMaterial.HandleAsync(query, cancellationToken);
        if (material.IsFailure)
        {
            _output.WriteLine(DescribeLoadFailure(material.Error));
            return false;
        }

        _output.WriteLine($"Uklanjanje priloga i veza: {material.Value.Name}");

        var sources = SourcesOf(material.Value);
        if (sources.Count == 0)
        {
            _output.WriteLine("Materijal nema priloga ni spoljnih veza.");
            return false;
        }

        WriteSources(sources);

        var selection = ReadSelection(sources);
        if (selection.IsFailure)
        {
            _output.WriteLine($"{selection.Error.Message} Ništa nije uklonjeno.");
            return false;
        }

        var selected = selection.Value;
        _output.Write(selected.ConfirmationQuestion + " (d/N): ");
        if (!IsConfirmed(_input.ReadLine() ?? string.Empty))
        {
            _output.WriteLine("Uklanjanje je otkazano. Ništa nije uklonjeno.");
            return false;
        }

        var result = selected.IsAttachment
            ? await _removeAttachment.HandleAsync(
                new RemoveMaterialAttachmentCommand(requestingUserId, materialId, selected.Id), cancellationToken)
            : await _removeLink.HandleAsync(
                new RemoveMaterialExternalLinkCommand(requestingUserId, materialId, selected.Id), cancellationToken);

        _output.WriteLine(result.IsSuccess
            ? selected.RemovedMessage
            : DescribeFailure(result.Error, selected));

        var removed = result.IsSuccess;
        if (removed)
        {
            _output.WriteLine();
            WriteRemaining(await _getMaterial.HandleAsync(query, cancellationToken));
        }

        return removed;
    }

    // Uklanjanje je već uspelo, pa greška čitanja ne menja ishod, nego se samo prijavljuje.
    private void WriteRemaining(MaterialResult<StaffMaterialDetails> material)
    {
        if (material.IsFailure)
        {
            _output.WriteLine($"Preostali prilozi i veze nisu prikazani: {material.Error.Message}");
            return;
        }

        var remaining = SourcesOf(material.Value);
        if (remaining.Count == 0)
            _output.WriteLine("Materijal više nema priloga ni spoljnih veza.");
        else
            WriteSources(remaining);
    }

    private static string DescribeLoadFailure(MaterialError error) =>
        error.Code == "materijal.nije_pronadjen"
            ? "Materijal nije pronađen."
            : $"Ništa nije uklonjeno: {error.Message}";

    // Prevod koda greške u tekst forme (ADR-0005); tekstovi su isti kao pre prelaska na MaterialResult.
    private static string DescribeFailure(MaterialError error, Source source) =>
        error.Code switch
        {
            "prilog.nije_pronadjen" or "veza.nije_pronadjena" => source.NotFoundMessage,
            "materijal.nije_pronadjen" => "Materijal nije pronađen.",
            _ => $"Ništa nije uklonjeno: {error.Message}",
        };

    // Prvo prilozi, pa veze; obe grupe upit vraća azbučno, pa su brojevi stabilni za isti sadržaj.
    private static IReadOnlyList<Source> SourcesOf(StaffMaterialDetails material) =>
        material.Attachments.Select(Source.ForAttachment)
            .Concat(material.Links.Select(Source.ForLink))
            .ToArray();

    private void WriteSources(IReadOnlyList<Source> sources)
    {
        _output.WriteLine($"Prilozi i veze ({sources.Count}):");
        for (var i = 0; i < sources.Count; i++)
            _output.WriteLine($"  {i + 1}. {sources[i].Description}");
    }

    // Ponavlja pitanje dok broj nije ispravan. Prazan unos (izbor.nije_unet) i kraj ulaza (unos.prekinut)
    // imaju različit kod, ali istu poruku, jer za korisnika oba znače da ništa nije izabrano.
    private MaterialResult<Source> ReadSelection(IReadOnlyList<Source> sources)
    {
        while (true)
        {
            _output.Write($"Broj za uklanjanje (1–{sources.Count}, Enter = ništa): ");
            var line = _input.ReadLine();

            if (line is null)
                return NothingSelected("unos.prekinut");

            if (string.IsNullOrWhiteSpace(line))
                return NothingSelected("izbor.nije_unet");

            if (int.TryParse(line.Trim(), out var number) && number >= 1 && number <= sources.Count)
                return MaterialResult<Source>.Success(sources[number - 1]);

            _output.WriteLine($"Unesite broj od 1 do {sources.Count}.");
        }
    }

    private static MaterialResult<Source> NothingSelected(string code) =>
        MaterialResult<Source>.Failure(code, "Ništa nije izabrano.", Source.Empty);

    private static bool IsConfirmed(string answer) =>
        answer.Trim().ToLowerInvariant() is "d" or "da";

    private sealed class Source
    {
        public Source(
            Guid id,
            bool isAttachment,
            string label,
            string description,
            string confirmationQuestion,
            string removedMessage,
            string notFoundMessage)
        {
            Id = id;
            IsAttachment = isAttachment;
            Label = label;
            Description = description;
            ConfirmationQuestion = confirmationQuestion;
            RemovedMessage = removedMessage;
            NotFoundMessage = notFoundMessage;
        }

        public Guid Id { get; }
        public bool IsAttachment { get; }
        public string Label { get; }
        public string Description { get; }
        public string ConfirmationQuestion { get; }
        public string RemovedMessage { get; }
        public string NotFoundMessage { get; }

        // Prazna stavka koju rezultat nosi kod neuspeha (ADR-0005).
        public static readonly Source Empty = new(
            Guid.Empty, isAttachment: false, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty);

        public static Source ForAttachment(MaterialDetailsAttachment attachment) => new(
            attachment.Id,
            isAttachment: true,
            attachment.OriginalFileName,
            $"[prilog] {attachment.OriginalFileName} " +
            $"({attachment.ContentType}, {FileSizeFormatter.Format(attachment.SizeInBytes)})",
            $"Ukloniti prilog '{attachment.OriginalFileName}'? Datoteka se trajno briše.",
            $"Prilog '{attachment.OriginalFileName}' je uklonjen.",
            $"Prilog '{attachment.OriginalFileName}' više ne postoji; možda je već uklonjen.");

        public static Source ForLink(MaterialDetailsLink link) => new(
            link.Id,
            isAttachment: false,
            link.Url,
            $"[veza] {link.Url}",
            $"Ukloniti vezu '{link.Url}'?",
            $"Veza '{link.Url}' je uklonjena.",
            $"Veza '{link.Url}' više ne postoji; možda je već uklonjena.");
    }
}
