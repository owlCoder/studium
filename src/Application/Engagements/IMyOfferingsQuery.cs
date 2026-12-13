using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Common;

namespace Application.Engagements;

/// <summary>
/// Use-case ugovor za US-7.2: izvođenja prijavljenog korisnika u dve liste, „Predajem” i „Upisan sam”.
/// Početni pregled (US-7.4), provera pristupa (US-7.10) i endpoint zavise od ovog interfejsa,
/// a ne od konkretne klase (princip inverzije zavisnosti).
/// </summary>
public interface IMyOfferingsQuery
{
    Task<Result<MyOfferingsDto>> HandleAsync(Guid userId, CancellationToken cancellationToken = default);
}
