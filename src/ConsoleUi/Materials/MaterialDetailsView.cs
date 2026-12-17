using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna strana detalja materijala za studenta (ST-009, US-11):
/// naziv, opis, spoljne veze i lista priloga sa izvornim nazivom, tipom i veličinom.
/// Prikaz je samo prezentacija: ko sme da vidi materijal (objavljen materijal,
/// aktivan student izvođenja) određuje <see cref="GetMaterialDetailsHandler"/>.
/// NAPOMENA: preuzimanje priloga (stavka 3) nije deo ovog koraka.
/// </summary>
public sealed class MaterialDetailsView
{
    private readonly GetMaterialDetailsHandler _handler;
    private readonly TextWriter _output;

    public MaterialDetailsView(GetMaterialDetailsHandler handler, TextWriter output)
    {
        _handler = handler;
        _output = output;
    }

    /// <summary>
    /// Ispisuje detalje materijala i vraća ih. Ako materijal nije dostupan, ispisuje razlog i vraća
    /// neuspeh iz <see cref="GetMaterialDetailsHandler"/> (vrednost su prazni detalji).
    /// </summary>
    public async Task<MaterialResult<MaterialDetails>> ShowAsync(
        Guid requestingUserId,
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        var result = await _handler.HandleAsync(
            new GetMaterialDetailsQuery(requestingUserId, materialId),
            cancellationToken);

        if (result.IsFailure)
        {
            _output.WriteLine($"Materijal nije dostupan: {DescribeFailure(result.Error)}");
            return result;
        }

        WriteNameAndDescription(result.Value);
        WriteLinks(result.Value.Links);
        WriteAttachments(result.Value.Attachments);
        return result;
    }

    // Nepostojeći i neobjavljen materijal daju isti tekst, pa student ne saznaje da nacrt postoji.
    private static string DescribeFailure(MaterialError error) =>
        error.Code == "materijal.nije_pronadjen"
            ? "ne postoji ili nije objavljen."
            : error.Message;

    private void WriteNameAndDescription(MaterialDetails details)
    {
        var description = details.Description.Length == 0 ? "(bez opisa)" : details.Description;

        _output.WriteLine(details.Name);
        _output.WriteLine($"Opis: {description}");
        _output.WriteLine();
    }

    private void WriteLinks(IReadOnlyList<MaterialDetailsLink> links)
    {
        _output.WriteLine($"Spoljne veze ({links.Count}):");
        if (links.Count == 0)
            _output.WriteLine("  (nema veza)");

        foreach (var link in links)
            _output.WriteLine($"  - {link.Url}");
    }

    private void WriteAttachments(IReadOnlyList<MaterialDetailsAttachment> attachments)
    {
        _output.WriteLine($"Prilozi ({attachments.Count}):");
        if (attachments.Count == 0)
            _output.WriteLine("  (nema priloga)");

        foreach (var attachment in attachments)
            _output.WriteLine($"  - {DescribeAttachment(attachment)}");
    }

    // US-11, stavka 2: izvorni naziv, tip i veličina, u istom obliku kao lista priloga za nastavnika.
    private static string DescribeAttachment(MaterialDetailsAttachment attachment) =>
        $"{attachment.OriginalFileName} ({attachment.ContentType}, {FileSizeFormatter.Format(attachment.SizeInBytes)})";
}
