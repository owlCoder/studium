using Application.Materials;
namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna akcija „gore” i „dole” za fasciklu (ST-010, US-09).
/// Forma samo poziva <see cref="ReorderMaterialFolderHandler"/> i ispisuje ishod:
/// pravo pristupa (ST-005) i granice nivoa ne proverava sama.
/// </summary>

public sealed class ReorderMaterialFolderForm
{
    private readonly ReorderMaterialFolderHandler _handler;
    private readonly TextWriter _output;

    public ReorderMaterialFolderForm(ReorderMaterialFolderHandler handler, TextWriter output)
    {
        _handler = handler;
        _output = output;
    }

    /// <summary>Pomera fasciklu za jedno mesto i vraća rezultat slučaja upotrebe.</summary>
    public async Task<MaterialResult<Unit>> RunAsync(
        Guid requestingUserId,
        MaterialFolderNode folder,
        ReorderDirection direction,
        CancellationToken cancellationToken = default)
    {
        var result = await _handler.HandleAsync(
            new ReorderMaterialFolderCommand(requestingUserId, folder.Id, direction),
            cancellationToken);

        _output.WriteLine(result.IsSuccess
            ? $"Fascikla „{folder.Name}” je pomerena {(direction == ReorderDirection.Up ? "gore" : "dole")}."
            : $"Redosled nije promenjen: {result.Error.Message}");

        return result;
    }
}
