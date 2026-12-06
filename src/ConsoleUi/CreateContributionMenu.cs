using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Contributions;
using Domain.Common;


namespace ConsoleUi;

public sealed class CreateContributionMenu
{
    private readonly ICreateContributionHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public CreateContributionMenu(ICreateContributionHandler handler, TextReader input, TextWriter output)
    {
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <param name="authorId">Prijavljeni student; u konzoli ga zadaje scenario, ne korisnik.</param>
    /// <param name="taskId">Zaduženje na koje se doprinos odnosi.</param>
    /// <param name="phaseId">Faza projekta.</param>
    public Result<Guid> Run(Guid authorId, Guid taskId, Guid phaseId)
    {
        _output.WriteLine("=== Evidentiranje doprinosa ===");
        _output.Write("Opis urađenog posla: ");
        string description = _input.ReadLine() ?? string.Empty;

        var evidence = new List<EvidenceInput>();
        _output.WriteLine("Dokazi: unesite vezu (http/https) ili putanju do datoteke; prazan red za kraj.");

        while (true)
        {
            _output.Write("Dokaz: ");
            string? line = _input.ReadLine();
            if (string.IsNullOrWhiteSpace(line))
                break;

            line = line.Trim();
            bool looksLikeLink = line.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                              || line.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

            evidence.Add(looksLikeLink ? new EvidenceInput(line, null) : new EvidenceInput(null, line));
        }

        Result<Guid> result = _handler.Handle(
            new CreateContributionCommand(authorId, taskId, phaseId, description, evidence));

        _output.WriteLine(result.IsSuccess
            ? $"Doprinos je evidentiran (stanje: Podnet). ID: {result.Value}"
            : $"Greška: {CreateContributionErrorCodes.MessageFor(result.Error)}");

        return result;
    }
}

