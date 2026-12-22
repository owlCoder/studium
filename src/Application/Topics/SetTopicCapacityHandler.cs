using Domain.Topics;

namespace Application.Topics;

/// <summary>
/// ST-022: nastavnik određuje najveći broj timova koji mogu uzeti projektnu temu.
/// Ovlašćenje nad konkretnom temom proverava se pre validacije; odbijen zahtev
/// ne menja prethodno sačuvanu vrednost. Razlog neuspeha vraća se kao status.
/// </summary>
public sealed class SetTopicCapacityHandler
{
    private readonly ITopicCapacityRepository _repository;
    private readonly ITopicCapacityAccess _access;

    public SetTopicCapacityHandler(
        ITopicCapacityRepository repository,
        ITopicCapacityAccess access)
    {
        _repository = repository;
        _access = access;
    }

    public async Task<SetTopicCapacityResult> HandleAsync(
        SetTopicCapacityCommand command,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return SetTopicCapacityResult.Canceled();
        }

        var access = await _access.CheckAsync(command.TopicId, cancellationToken);

        switch (access)
        {
            case TopicCapacityAccess.TopicNotFound:
                return SetTopicCapacityResult.TopicNotFound();
            case TopicCapacityAccess.Allowed:
                break;
            default:
                return SetTopicCapacityResult.Forbidden();
        }

        var creation = TopicCapacity.TryCreate(command.Capacity);

        if (!creation.IsSuccess || creation.Value is not { } capacity)
        {
            return SetTopicCapacityResult.InvalidRequest(creation.Error);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return SetTopicCapacityResult.Canceled();
        }

        await _repository.SaveAsync(command.TopicId, capacity, cancellationToken);

        return SetTopicCapacityResult.Saved(capacity);
    }
}
