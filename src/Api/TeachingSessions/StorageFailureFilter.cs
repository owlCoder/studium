namespace Api.TeachingSessions;

/// <summary>
/// Kvar skladišta termina i prisustva (ST-031, ST-032): fajl ne može da se upiše
/// ili pročita (pun disk, folder samo za čitanje, fajl zaključan duže vreme, neispravan JSON).
/// Umesto neobrađenog izuzetka i odgovora 500, korisnik dobija 503 sa porukom
/// da zahtev nije sačuvan, a pravi uzrok se upisuje u log.
/// </summary>
public static class StorageFailureFilter
{
    public const string Message = "Podaci trenutno ne mogu da se sačuvaju ili učitaju. Pokušajte ponovo.";

    public static async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(StorageFailureFilter))
                .LogError(ex, "Kvar skladišta termina i prisustva: {Method} {Path}",
                    context.HttpContext.Request.Method, context.HttpContext.Request.Path);

            return TeachingProblems.StorageUnavailable();
        }
    }
}
