using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Studium.Domain.Reviews;

namespace Studium.Application.Reviews.Dorada
{
    
    public interface IZadatakStatusReader
    {
        Task<bool?> JeZadatakObjavljenAsync(Guid zadatakId, CancellationToken ct = default);
    }

    
    public interface IDoradaRepository
    {
        Task<VerzijaPredaje?> GetVerzijaByIdAsync(Guid verzijaId, CancellationToken ct = default);
        Task<IReadOnlyList<VerzijaPredaje>> GetVerzijeStudentaAsync(Guid studentId, Guid zadatakId, CancellationToken ct = default);
        Task AddVerzijaAsync(VerzijaPredaje verzija, CancellationToken ct = default);

        Task<PregledVerzije?> GetPregledBySubmissionIdAsync(Guid submissionId, CancellationToken ct = default);
        Task AddPregledAsync(PregledVerzije pregled, CancellationToken ct = default);
    }
}