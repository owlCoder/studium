using System;
using System.Threading;
using System.Threading.Tasks;
using Studium.Domain.Enums;

namespace Studium.Application.Reviews
{
    public class StanjePregledaDto
    {
        public Guid RadId { get; set; }
        public bool ImaObjavljenPregled { get; set; }
        public ReviewState? Stanje { get; set; }
        public ReviewOutcome? Ishod { get; set; }
        public bool DozvoljenaDorada { get; set; }
        public DateTime? NoviRok { get; set; }
    }

    public interface IPregledStanjeAdapter
    {
        Task<StanjePregledaDto> DobaviStanjePregledaAsync(Guid radId, CancellationToken cancellationToken = default);
    }

    public class PregledStanjeAdapter : IPregledStanjeAdapter
    {
        private readonly Studium.Application.Interfaces.Repositories.IReviewRepository _repository;

        public PregledStanjeAdapter(Studium.Application.Interfaces.Repositories.IReviewRepository repository)
        {
            _repository = repository;
        }

        public async Task<StanjePregledaDto> DobaviStanjePregledaAsync(Guid radId, CancellationToken cancellationToken = default)
        {
            if (radId == Guid.Empty)
            {
                return new StanjePregledaDto
                {
                    RadId = radId,
                    ImaObjavljenPregled = false,
                    DozvoljenaDorada = false
                };
            }

            var pregled = await _repository.GetByRadIdAsync(radId, cancellationToken);

            // Ako pregled ne postoji ili je još uvek nacrt, ST-013 ga vidi kao neobjavljenog
            if (pregled == null || pregled.State != ReviewState.Objavljen)
            {
                return new StanjePregledaDto
                {
                    RadId = radId,
                    ImaObjavljenPregled = false,
                    Stanje = null,
                    Ishod = null,
                    DozvoljenaDorada = false,
                    NoviRok = null
                };
            }

            return new StanjePregledaDto
            {
                RadId = pregled.RadId,
                ImaObjavljenPregled = true,
                Stanje = pregled.State,
                Ishod = pregled.Outcome,
                DozvoljenaDorada = pregled.Outcome == ReviewOutcome.PotrebnaDorada,
                NoviRok = pregled.NoviRok
            };
        }
    }
}