using Application.Materials;

namespace ConsoleUi.Materials;

/// <summary>
/// Konzolna akcija „gore” i „dole” za materijal (ST-010, US-09).
/// Forma samo poziva <see cref="ReorderMaterialHandler"/> i ispisuje ishod:
/// pravo pristupa (ST-005) i granice nivoa ne proverava sama.
/// </summary>
public sealed class ReorderMaterialForm
{
    private readonly ReorderMaterialHandler _handler;
    private readonly TextWriter _output;

    public ReorderMaterialForm(ReorderMaterialHandler handler, TextWriter output)
    {
        _handler = handler;
        _output = output;
    }

    /// <summary>Pomera materijal za jedno mesto i vraća rezultat slučaja upotrebe.</summary>
    public async Task<MaterialResult<Unit>> RunAsync(
        Guid requestingUserId,
        Guid materialId,
        string materialName,
        ReorderDirection direction,
        CancellationToken cancellationToken = default)
    {
        var result = await _handler.HandleAsync(
            new ReorderMaterialCommand(requestingUserId, materialId, direction),
            cancellationToken);

        _output.WriteLine(result.IsSuccess
            ? $"Materijal „{materialName}” je pomeren {(direction == ReorderDirection.Up ? "gore" : "dole")}."
            : $"Redosled nije promenjen: {result.Error.Message}");

        return result;
    }
}
