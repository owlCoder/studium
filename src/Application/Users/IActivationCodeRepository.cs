using Domain.Users;

namespace Application.Users;

public interface IActivationCodeRepository
{
    Task SaveAsync(ActivationCode code, CancellationToken cancellationToken = default);

    Task<ActivationCode?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}
