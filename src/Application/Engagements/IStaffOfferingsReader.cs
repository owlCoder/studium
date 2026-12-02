using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Engagements;

public interface IStaffOfferingsReader
{
    Task<IReadOnlyList<TeachingOfferingDto>> ListActiveForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
