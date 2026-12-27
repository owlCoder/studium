using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna akcija „Ukloni” sa potvrdom za fasciklu (ST-010, US-10).
/// Podrazumevani odgovor je „ne”, pa prazan red, kraj ulaza ili bilo šta osim „d”/„da” odustaje
/// bez izmene (isti obrazac kao <see cref="WithdrawMaterialForm"/>).
/// Za fasciklu koja je u prikazu neprazna potvrda se ne traži, jer uklanjanje nije moguće.
/// Forma je samo prezentacija: pravo pristupa (ST-005) i zabranu uklanjanja neprazne fascikle
/// sprovodi <see cref="RemoveMaterialFolderHandler"/>, i kada se sadržaj promeni posle učitavanja prikaza.
/// </summary>
public sealed class RemoveMaterialFolderForm
{
    private readonly RemoveMaterialFolderHandler _handler;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public RemoveMaterialFolderForm(
        RemoveMaterialFolderHandler handler,
        TextReader input,
        TextWriter output)
    {
        _handler = handler;
        _input = input;
        _output = output;
    }

    /// <summary>
    /// Uklanja fasciklu <paramref name="folder"/> iz već učitane strukture. Ako ništa nije uklonjeno,
    /// vraća neuspeh: <c>fascikla.nije_prazna</c> za fasciklu sa sadržajem, <c>unos.prekinut</c> kad
    /// korisnik ne potvrdi, a inače grešku iz <see cref="RemoveMaterialFolderHandler"/>.
    /// </summary>
    public async Task<MaterialResult<Unit>> RunAsync(
        Guid requestingUserId,
        MaterialFolderNode folder,
        CancellationToken cancellationToken = default)
    {
        _output.WriteLine($"Uklanjanje fascikle „{folder.Name}”");

        if (!folder.IsEmpty)
            return NotRemoved(MaterialFolderErrors.NotEmptyCode, MaterialFolderErrors.NotEmptyMessage);

        _output.Write($"Ukloniti fasciklu „{folder.Name}”? (d/N): ");
        var answer = _input.ReadLine();
        if (!ConfirmationAnswer.IsConfirmed(answer))
        {
            if (answer is null)
                _output.WriteLine();
            const string message = "Uklanjanje je otkazano. Fascikla nije uklonjena.";
            _output.WriteLine(message);
            return MaterialResult<Unit>.Failure("unos.prekinut", message, new Unit());
        }

        var result = await _handler.HandleAsync(
            new RemoveMaterialFolderCommand(requestingUserId, folder.Id),
            cancellationToken);
        if (result.IsFailure)
            return NotRemoved(result.Error.Code, result.Error.Message);

        _output.WriteLine($"Fascikla „{folder.Name}” je uklonjena.");
        return result;
    }

    private MaterialResult<Unit> NotRemoved(string code, string message)
    {
        _output.WriteLine($"Fascikla nije uklonjena: {message}");
        return MaterialResult<Unit>.Failure(code, message, new Unit());
    }
}
