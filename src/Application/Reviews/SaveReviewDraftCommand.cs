using Domain.Reviews;

namespace Application.Reviews;

public class SaveReviewDraftCommand
{
    /// <summary>ID predaje na koju se pregled odnosi.</summary>
    public Guid RadId { get; set; }
    public string? Komentar { get; set; }
    /// <summary>Prijavljeni korisnik iz sesije, nikad iz tela zahteva.</summary>
    public Guid AutorId { get; set; }
    public ReviewOutcome? Outcome { get; set; }
}
