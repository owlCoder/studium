using Domain.Reviews;

namespace Application.Reviews;

public class PublishReviewCommand
{
    /// <summary>ID predaje na koju se pregled odnosi.</summary>
    public Guid RadId { get; set; }
    /// <summary>Prijavljeni korisnik iz sesije, nikad iz tela zahteva.</summary>
    public Guid AutorId { get; set; }
    public ReviewOutcome Outcome { get; set; }
    /// <summary>Obavezan i samo za ishod „Potrebna dorada”.</summary>
    public DateTime? NoviRok { get; set; }
}
