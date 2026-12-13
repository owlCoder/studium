using Application.Users;
using Domain.Users;

namespace Infrastructure.Users;

public sealed class InMemoryActivationCodeRepository : IActivationCodeRepository
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, ActivationCode> _byUser = new();
    private readonly Dictionary<string, ActivationCode> _byCode = new(StringComparer.Ordinal);

    public Task SaveAsync(ActivationCode code, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(code);

        lock (_gate)
        {
            if (_byUser.TryGetValue(code.UserId, out var old))
            {
                _byCode.Remove(old.Code);   
            }
            _byUser[code.UserId] = code;
            _byCode[code.Code] = code;
        }

        return Task.CompletedTask;
    }

    public Task<ActivationCode?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _byCode.TryGetValue(code, out var found);
            return Task.FromResult(found);
        }
    }
}
