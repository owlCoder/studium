using Domain.TeamActivities;

namespace Application.TeamActivities;

/// <summary>
/// Dodaje timsku aktivnost u izvođenje koje razrešava <see cref="ITeamActivityContextReader"/>.
/// Oznaka iz URL-a se ne tumači ovde: dokle god čitač vraća
/// <see cref="TeamActivityContext"/>, slučaj upotrebe ne zna kako je oznaka nastala.
/// Kanonski zapis je ST-007 <see cref="Domain.Activities.Activity"/>, a
/// <see cref="TeamActivity"/> ga dopunjuje nazivom, opisom i početkom.
/// Neispravni podaci i otkazan zahtev vraćaju se kao status, bez izuzetaka.
/// </summary>
public sealed class CreateTeamActivityHandler
{
    private readonly ITeamActivityRepository _repository;
    private readonly ITeamActivityContextReader _contextReader;

    public CreateTeamActivityHandler(
        ITeamActivityRepository repository,
        ITeamActivityContextReader contextReader)
    {
        _repository = repository;
        _contextReader = contextReader;
    }

    public async Task<CreateTeamActivityResult> HandleAsync(
        CreateTeamActivityCommand command,
        CancellationToken cancellationToken = default)
    {
        var lookup = await _contextReader.ResolveAsync(command.ContextSlug, cancellationToken);

        if (!lookup.IsSuccess)
        {
            return lookup.Status switch
            {
                TeamActivityContextStatus.NotFound =>
                    CreateTeamActivityResult.ContextNotFound(command.ContextSlug),
                TeamActivityContextStatus.Canceled =>
                    CreateTeamActivityResult.Canceled(),
                _ => CreateTeamActivityResult.InvalidRequest(
                    lookup.Error ?? $"Oznaka konteksta \"{command.ContextSlug}\" nije jedinstvena.")
            };
        }

        var creation = TeamActivity.TryCreate(
            Guid.NewGuid(),
            lookup.Context!.OfferingId,
            command.Name,
            command.Description,
            command.StartDate,
            command.EndDate);

        if (creation.TeamActivity is not { } activity)
        {
            return CreateTeamActivityResult.InvalidRequest(
                creation.Error ?? "Nevažeći podaci aktivnosti.");
        }

        var outcome = await _repository.AddAsync(activity, cancellationToken);

        return outcome.Status switch
        {
            TeamActivityAddStatus.Added => CreateTeamActivityResult.Created(TeamActivityListItem.From(activity)),
            TeamActivityAddStatus.DuplicateId => CreateTeamActivityResult.Conflict(
                "Aktivnost sa istim identifikatorom već postoji."),
            TeamActivityAddStatus.Canceled => CreateTeamActivityResult.Canceled(),
            _ => CreateTeamActivityResult.InvalidRequest("Aktivnost nije ispravna.")
        };
    }
}
