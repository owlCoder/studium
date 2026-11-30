using Application.Materials;
using Domain.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolno polje za unos spoljne veze materijala (ST-009, US-03).
/// Traži punu adresu (npr. https://example.org/predavanje); prazan unos (Enter)
/// znači da se veza ne dodaje. Neispravna adresa ispisuje razlog i ponavlja pitanje,
/// a kraj ulaza odustaje od unosa.
/// Pravila veze sprovodi <see cref="MaterialExternalLinkRules"/>; polje ih ne duplira.
/// NAPOMENA: polje samo prikuplja i proverava vezu, ne čuva je. Čuvanje veze, ubacivanje
/// polja u formu materijala i provera nastavnog osoblja (ST-005) nisu deo ovog koraka.
/// </summary>
public sealed class ExternalLinkField
{
    public const string Prompt = "Spoljna veza (puna adresa, npr. https://example.org; Enter = bez veze): ";

    private readonly TextReader _input;
    private readonly TextWriter _output;

    public ExternalLinkField(TextReader input, TextWriter output)
    {
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Vraća proverenu vezu za zadati materijal ili <c>null</c> ako korisnik
    /// ne doda vezu (prazan unos), prekine unos, ili materijal nije zadat.
    /// </summary>
    public MaterialExternalLink? Read(Guid materialId)
    {
        if (materialId == Guid.Empty)
        {
            _output.WriteLine("Veza nije dodata: Materijal mora biti zadat.");
            return null;
        }

        while (true)
        {
            _output.Write(Prompt);
            var line = _input.ReadLine();

            if (line is null)
            {
                _output.WriteLine();
                _output.WriteLine("Unos je prekinut. Veza nije dodata.");
                return null;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                _output.WriteLine("Veza nije dodata.");
                return null;
            }

            var link = MaterialExternalLinkRules.Create(Guid.NewGuid(), materialId, line);
            if (link.IsSuccess)
            {
                _output.WriteLine($"Uneta veza: {link.Value.Url.AbsoluteUri}");
                return link.Value;
            }

            _output.WriteLine($"Veza nije prihvaćena: {link.Error.Message}");
        }
    }
}
