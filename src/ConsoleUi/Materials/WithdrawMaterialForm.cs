using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna akcija „Povuci“ sa potvrdom (ST-009, US-09, tačka 3).
/// Prikazuje naziv i stanje materijala i traži izričitu potvrdu; podrazumevani odgovor je „ne“,
/// pa prazan unos, kraj ulaza ili bilo šta osim „d“/„da“ otkazuje povlačenje bez promene stanja.
/// Podatke čita samo preko <see cref="GetMaterialForStaffHandler"/>, pa korisnik koji nije nastavno
/// osoblje izvođenja ne vidi ni naziv ni stanje materijala.
/// Ovo je prezentacija, ne bezbednosna kontrola: pravo povlačenja (nastavno osoblje izvođenja,
/// ST-005) i dozvoljeno stanje proverava <see cref="WithdrawMaterialHandler"/>.
/// Ishodi oba handlera se čitaju iz <see cref="MaterialResult{TValue}"/> (<c>IsFailure</c> i
/// <c>Error.Code</c>), bez <c>try/catch</c> (ADR-0005).
/// </summary>
public sealed class WithdrawMaterialForm
{
    private readonly GetMaterialForStaffHandler _getMaterial;
    private readonly WithdrawMaterialHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public WithdrawMaterialForm(
        GetMaterialForStaffHandler getMaterial,
        WithdrawMaterialHandler handler,
        TextReader input,
        TextWriter output)
    {
        _getMaterial = getMaterial;
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća <c>true</c> samo ako je materijal povučen.
    /// </summary>
    public async Task<bool> RunAsync(
        Guid requestingUserId,
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        var loaded = await _getMaterial.HandleAsync(
            new GetMaterialForStaffQuery(requestingUserId, materialId),
            cancellationToken);
        if (loaded.IsFailure)
        {
            _output.WriteLine(DescribeFailure(loaded.Error));
            return false;
        }

        var material = loaded.Value;
        _output.WriteLine("Povlačenje materijala");
        _output.WriteLine($"  Naziv: {material.Name}");
        _output.WriteLine($"  Stanje: {DisplayState(material.PublicationState)}");

        if (material.PublicationState != MaterialPublicationState.Published)
        {
            _output.WriteLine("Povući se može samo objavljen materijal.");
            return false;
        }

        _output.WriteLine("Posle povlačenja studenti više ne vide materijal. " +
                          "Materijal se ne briše i može se ponovo objaviti.");
        _output.Write($"Povući materijal '{material.Name}'? (d/N): ");
        if (!IsConfirmed(_input.ReadLine() ?? string.Empty))
        {
            _output.WriteLine("Povlačenje je otkazano. Materijal je i dalje objavljen.");
            return false;
        }

        var result = await _handler.HandleAsync(
            new WithdrawMaterialCommand(requestingUserId, materialId),
            cancellationToken);

        if (result.IsSuccess)
        {
            _output.WriteLine("Materijal je povučen. Studenti ga više ne vide.");
            return true;
        }

        _output.WriteLine(DescribeFailure(result.Error));
        return false;
    }

    // Isti prevod koda greške važi za čitanje podataka i za povlačenje (ADR-0005).
    private static string DescribeFailure(MaterialError error) => error.Code switch
    {
        "materijal.nije_pronadjen" => "Materijal nije pronađen.",
        "materijal.nije_objavljen" => "Materijal nije povučen: povući se može samo objavljen materijal.",
        // materijal.pristup_odbijen, zahtev.otkazan i greške repozitorijuma.
        _ => $"Materijal nije povučen: {error.Message}"
    };

    private static bool IsConfirmed(string answer) =>
        answer.Trim().ToLowerInvariant() is "d" or "da";

    private static string DisplayState(MaterialPublicationState state) => state switch
    {
        MaterialPublicationState.Draft => "nacrt",
        MaterialPublicationState.Published => "objavljen",
        MaterialPublicationState.Withdrawn => "povučen",
        _ => state.ToString()
    };
}
