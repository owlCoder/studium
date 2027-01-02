using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna forma za izbor i slanje datoteka u materijal, sa prikazom liste priloga (ST-009, US-04).
/// Nastavnik unosi putanje do datoteka, po jednu u redu; prazan red završava izbor.
/// Pre izbora forma prikazuje dozvoljene tipove i maksimalnu veličinu, a datoteku koja
/// ih ne zadovoljava odbija već pri unosu (US-05, provera na klijentu).
/// Provera na klijentu nije bezbednosna kontrola: pravo pristupa (ST-005), tip i veličinu
/// (US-05) i rezultat po datoteci (US-06) i dalje određuje <see cref="UploadMaterialAttachmentsHandler"/>.
/// Listu priloga čita preko <see cref="GetMaterialForStaffHandler"/>, a ne direktno iz repozitorijuma.
/// Greške se vraćaju kroz <see cref="MaterialResult{TValue}"/>, bez izuzetaka i <c>null</c> (ADR-0005).
/// </summary>
public sealed class UploadAttachmentsForm
{
    // Tip sadržaja za datoteke koje se biraju sa diska; konzola ga ne dobija od pregledača.
    private static readonly IReadOnlyDictionary<string, string> ContentTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [".txt"] = "text/plain",
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".zip"] = "application/zip",
        };

    private const string DefaultContentType = "application/octet-stream";

    private readonly UploadMaterialAttachmentsHandler _handler;
    private readonly GetMaterialForStaffHandler _getMaterial;
    private readonly AttachmentUploadPolicy _policy;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public UploadAttachmentsForm(
        UploadMaterialAttachmentsHandler handler,
        GetMaterialForStaffHandler getMaterial,
        AttachmentUploadPolicy policy,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _getMaterial = getMaterial;
        _policy = policy;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća rezultat po poslatoj datoteci. Ako ništa nije poslato, vraća neuspeh (vrednost je
    /// prazna lista): <c>unos.prekinut</c> (kraj ulaza pre praznog reda), <c>prilog.validacija</c>
    /// (nije izabrana nijedna datoteka ili su sve izabrane u međuvremenu nestale) ili grešku
    /// <see cref="UploadMaterialAttachmentsHandler"/> (npr. odbijen pristup, nepostojeći materijal).
    /// </summary>
    public async Task<MaterialResult<IReadOnlyList<AttachmentUploadResult>>> RunAsync(
        Guid requestingUserId,
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine("Otpremanje priloga");
        // US-05: nastavnik unapred vidi koje datoteke sme da priloži.
        _output.WriteLine($"Dozvoljeni tipovi: {_policy.AllowedExtensionsDisplay}");
        _output.WriteLine($"Najveća veličina jedne datoteke: {_policy.MaxSizeDisplay}");
        _output.WriteLine("Unesite putanju do datoteke, po jednu u redu. Prazan red završava izbor.");

        var paths = new List<string>();
        while (true)
        {
            _output.Write($"Datoteka {paths.Count + 1}: ");
            var line = _input.ReadLine();

            if (line is null)
            {
                _output.WriteLine();
                return NothingSent("unos.prekinut", "Unos je prekinut. Nijedna datoteka nije poslata.");
            }

            var path = NormalizePath(line);
            if (path.Length == 0)
                break;

            if (!File.Exists(path))
            {
                _output.WriteLine($"Datoteka '{path}' ne postoji.");
                continue;
            }

            // US-05, provera na klijentu: odbijena datoteka se ne dodaje u izbor,
            // a poruka je ista kao kada je odbije server.
            var check = CheckAgainstPolicy(path);
            if (check.IsFailure)
            {
                _output.WriteLine(check.Error.Message);
                continue;
            }

            paths.Add(path);
        }

        // Datoteka može da nestane između izbora i slanja. Takva se izostavlja uz poruku,
        // a ostale se šalju, isto kao kod datoteke odbijene pri unosu.
        var files = new List<UploadedFile>();
        foreach (var path in paths)
        {
            var length = ReadLength(path);
            if (length.IsFailure)
            {
                _output.WriteLine(length.Error.Message);
                continue;
            }

            files.Add(new UploadedFile(
                Path.GetFileName(path),
                ContentTypeFor(path),
                length.Value,
                () => File.OpenRead(path)));
        }

        if (files.Count == 0)
            return NothingSent("prilog.validacija", "Nije izabrana nijedna datoteka. Ništa nije poslato.");

        var result = await _handler.HandleAsync(
            new UploadMaterialAttachmentsCommand(requestingUserId, materialId, files), cancellationToken);

        if (result.IsFailure)
        {
            _output.WriteLine(DescribeFailure(result.Error));
            return result;
        }

        _output.WriteLine();
        _output.WriteLine("Rezultat otpremanja:");
        foreach (var fileResult in result.Value)
        {
            var status = fileResult.Saved ? "sačuvano" : "nije sačuvano";
            _output.WriteLine($" [{status}] {fileResult.Message}");
        }
        await WriteAttachmentListAsync(requestingUserId, materialId, cancellationToken);
        return result;
    }

    // Ništa nije poslato: poruka se ispisuje, a pozivalac dobija neuspeh sa praznom listom.
    private MaterialResult<IReadOnlyList<AttachmentUploadResult>> NothingSent(string code, string message)
    {
        _output.WriteLine(message);
        return MaterialResult<IReadOnlyList<AttachmentUploadResult>>.Failure(
            code, message, Array.Empty<AttachmentUploadResult>());
    }

    // Pravo pristupa proverava upit. Datoteke su već poslate, pa greška čitanja ne menja rezultat slanja.
    private async Task WriteAttachmentListAsync(
        Guid requestingUserId,
        Guid materialId,
        CancellationToken cancellationToken)
    {
        var material = await _getMaterial.HandleAsync(
            new GetMaterialForStaffQuery(requestingUserId, materialId), cancellationToken);

        _output.WriteLine();
        if (material.IsFailure)
        {
            _output.WriteLine($"Lista priloga nije prikazana: {material.Error.Message}");
            return;
        }

        var attachments = material.Value.Attachments;
        _output.WriteLine($"Prilozi materijala ({attachments.Count}):");

        if (attachments.Count == 0)
        {
            _output.WriteLine("  (nema priloga)");
            return;
        }

        foreach (var attachment in attachments)
        {
            _output.WriteLine(
                $"  - {attachment.OriginalFileName} ({attachment.ContentType}, {FileSizeFormatter.Format(attachment.SizeInBytes)})");
        }
    }

    // US-05, provera na klijentu: isti kodovi i poruke kao kada datoteku odbije server
    // (AttachFileToMaterialHandler), pa korisnik uvek dobija istu poruku.
    private MaterialResult CheckAgainstPolicy(string path)
    {
        var fileName = Path.GetFileName(path);

        if (!_policy.IsAllowedFileName(fileName))
            return MaterialResult.Failure(
                "prilog.tip_nije_dozvoljen",
                _policy.DescribeRejection(AttachmentRejectionReason.UnsupportedType, fileName));

        var length = ReadLength(path);
        if (length.IsFailure)
            return MaterialResult.Failure(length.Error.Code, length.Error.Message);

        if (!_policy.IsWithinMaxSize(length.Value))
            return MaterialResult.Failure(
                "prilog.prevelik",
                _policy.DescribeRejection(AttachmentRejectionReason.TooLarge, fileName));

        return MaterialResult.Success();
    }

    // Granica prema disku: datoteka može da nestane ili postane nedostupna posle provere
    // File.Exists, a FileInfo.Length tada baca izuzetak. Greška se hvata ovde i odmah
    // vraća kao MaterialResult, pa forma ne puca.
    private static MaterialResult<long> ReadLength(string path)
    {
        try
        {
            return MaterialResult<long>.Success(new FileInfo(path).Length);
        }
        catch (FileNotFoundException)
        {
            return Unreadable($"Datoteka '{path}' ne postoji.");
        }
        catch (IOException)
        {
            return Unreadable($"Datoteka '{path}' nije dostupna.");
        }
        catch (UnauthorizedAccessException)
        {
            return Unreadable($"Datoteka '{path}' nije dostupna.");
        }
    }

    private static MaterialResult<long> Unreadable(string message) =>
        MaterialResult<long>.Failure("prilog.validacija", message, 0);

    // Putanja kopirana iz Windows Explorer-a ("Copy as path") stiže pod navodnicima.
    private static string NormalizePath(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"')
            trimmed = trimmed[1..^1].Trim();
        return trimmed;
    }

    private static string ContentTypeFor(string path) =>
        ContentTypes.TryGetValue(Path.GetExtension(path), out var type) ? type : DefaultContentType;

    // Prevodi grešku celog zahteva u poruku za konzolu; tekstovi su isti kao pre prelaska na MaterialResult.
    private static string DescribeFailure(MaterialError error) =>
        error.Code switch {
            "materijal.nije_pronadjen" => "Datoteke nisu poslate: materijal ne postoji.",
            "prilog.tip_nije_dozvoljen" or "prilog.prevelik" => $"Datoteke nisu poslate. {error.Message}",
            _ => $"Datoteke nisu poslate: {error.Message}",
        };
}
