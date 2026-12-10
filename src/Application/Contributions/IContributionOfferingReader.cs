namespace Application.Contributions;

/// <summary>
/// Port: kom izvođenju predmeta pripada zaduženje na koje se doprinos odnosi.
/// Nastavno osoblje sme da vidi i pregleda samo doprinose izvođenja na kojima je angažovano
/// (ST-026), pa je ova veza potrebna za svaku proveru prava.
/// Prava implementacija dolazi sa ST-025 (zaduženja → tim → izvođenje); do tada se koristi
/// privremeni memorijski adapter (Infrastructure.Contributions.InMemoryContributionOfferingReader).
/// </summary>
public interface IContributionOfferingReader
{
    /// <returns>ID izvođenja ili <c>null</c> ako se za zaduženje ne zna (tada niko od osoblja nema pristup).</returns>
    Guid? FindOfferingId(Guid taskId);
}
