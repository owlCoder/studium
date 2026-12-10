using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Contributions;

public sealed record CreateContributionCommand(Guid AuthorId, Guid TaskId, Guid PhaseId, string Description, IReadOnlyList<EvidenceInput> Evidence);

public sealed record EvidenceInput(string? Link, string? FilePath);
