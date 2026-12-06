using System.Text.Json;

namespace Api.TeachingSessions;

/// <summary>
/// Čita JSON telo zahteva za termine i prisustvo. Neispravan JSON, polje pogrešnog oblika
/// ili telo koje nije JSON daju 400 ili 415 sa porukom na srpskom. Kada telo čita sam .NET,
/// u okruženju Development neuspeh se prikazuje kao tehnički ispis izuzetka.
/// </summary>
public static class TeachingRequestBody
{
    public const string InvalidJsonMessage =
        "Telo zahteva nije ispravan JSON ili neko polje ima pogrešan oblik (npr. datum ili identifikator).";

    public const string MissingMessage = "Telo zahteva je obavezno.";

    public const string NotJsonMessage = "Telo zahteva mora biti JSON (Content-Type: application/json).";

    /// <returns>Pročitano telo, ili odgovor sa greškom kada telo ne može da se pročita.</returns>
    public static async Task<(T? Body, IResult? Error)> ReadAsync<T>(
        HttpRequest request,
        CancellationToken cancellationToken)
        where T : class
    {
        if (!request.HasJsonContentType())
            return (null, Results.Problem(
                title: "Nepodržan oblik zahteva", detail: NotJsonMessage,
                statusCode: StatusCodes.Status415UnsupportedMediaType));

        if (request.ContentLength == 0)
            return (null, TeachingProblems.Invalid(MissingMessage));

        try
        {
            var body = await request.ReadFromJsonAsync<T>(cancellationToken);
            return body is null
                ? (null, TeachingProblems.Invalid(MissingMessage))
                : (body, null);
        }
        catch (JsonException)
        {
            return (null, TeachingProblems.Invalid(InvalidJsonMessage));
        }
        catch (BadHttpRequestException)
        {
            // Telo nije moglo da se pročita do kraja (npr. prekinut ili prevelik zahtev).
            return (null, TeachingProblems.Invalid(InvalidJsonMessage));
        }
    }
}
