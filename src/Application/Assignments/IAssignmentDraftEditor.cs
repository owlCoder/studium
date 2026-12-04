using Domain.Assignments;
using Domain.Results;

namespace Application.Assignments;

public interface IAssignmentDraftEditor
{
    // Neuspeh ne menja prethodni zapis. Zastarelo čitanje se odbija umesto prepisivanja.
    Task<Result> ReplaceAsync(Assignment expected, Assignment replacement,
        CancellationToken cancellationToken = default);
}
