using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Models;

namespace Application.Contributions;

public sealed class CreateContributionHandler : ICreateContributionHandler
{
    private readonly IContributionWriter _writer;
    private readonly ITeamMembershipReader _membership;
    private readonly IPhaseLockChecker _phaseLock;

    public CreateContributionHandler(IContributionWriter writer,
                                     ITeamMembershipReader membership,
                                     IPhaseLockChecker phaseLock)
    {
        _writer = writer;
        _membership = membership;
        _phaseLock = phaseLock;
    }

    public Result<Guid> Handle(CreateContributionCommand command)
    {
        if (command is null)
            return Result<Guid>.Failure(CreateContributionErrorCodes.RequestRequired, Guid.Empty);

        if (command.AuthorId == Guid.Empty)
            return Result<Guid>.Failure(ContributionErrorCodes.UserRequired, Guid.Empty);

        // Prava pristupa: doprinos evidentira samo član tima kome zaduženje pripada.
        if (!_membership.IsTeamMember(command.AuthorId, command.TaskId))
            return Result<Guid>.Failure(CreateContributionErrorCodes.NotTeamMember, Guid.Empty);

        // Rok: posle zaključavanja faze nema novih doprinosa.
        if (_phaseLock.IsLocked(command.PhaseId))
            return Result<Guid>.Failure(CreateContributionErrorCodes.PhaseLocked, Guid.Empty);

        IEnumerable<Evidence> evidence = (command.Evidence ?? Array.Empty<EvidenceInput>()).Select(ToEvidence);

        Result<Contribution> created = Contribution.Create(command.TaskId,
                                                           command.AuthorId,
                                                           command.PhaseId,
                                                           command.Description,
                                                           evidence);
        if (created.IsFailure)
            return Result<Guid>.Failure(created.Error, Guid.Empty);

        _writer.Add(created.Value!);
        return Result<Guid>.Success(created.Value!.Id);
    }

    private static Evidence ToEvidence(EvidenceInput? input) => new()
    {
        Link = input?.Link?.Trim() ?? string.Empty,
        FilePath = input?.FilePath?.Trim() ?? string.Empty,
        AddedAt = DateTime.Now
    };
}

