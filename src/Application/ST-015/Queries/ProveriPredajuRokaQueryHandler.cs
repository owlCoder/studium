using MediatR;
using Studium.Domain.ST015.Repositories;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Studium.Application.ST015.Queries;

public class ProveriPredajuRokaQueryHandler : IRequestHandler<ProveriPredajuRokaQuery, RezultatProverePredajeDto>
{
    private readonly IRokoviRepository _repository;

    public ProveriPredajuRokaQueryHandler(IRokoviRepository repository)
    {
        _repository = repository;
    }

    public async Task<RezultatProverePredajeDto> Handle(ProveriPredajuRokaQuery request, CancellationToken cancellationToken)
    {
        if (request.JeNastavnik)
        {
            var imaPravo = await _repository.DaLiNastavnikImaPravoNadZadatkomAsync(
                request.AkterId, request.ZadatakId, cancellationToken);

            if (!imaPravo)
                throw new UnauthorizedAccessException("Nastavnik nema pravo pristupa ovom zadatku.");
        }
        else if (request.AkterId != request.StudentId)
        {
            throw new UnauthorizedAccessException("Student nema pravo da proverava predaju drugog studenta.");
        }

        var zadatak = await _repository.GetZadatakAsync(request.ZadatakId, cancellationToken)
            ?? throw new ArgumentException($"Zadatak sa ID {request.ZadatakId} nije pronađen.");

        var studentRok = await _repository.GetStudentRokAsync(request.StudentId, request.ZadatakId, cancellationToken);

        var primenljiviRedovniRok = studentRok != null
            ? studentRok.IzracunajPrimenljiviRok(zadatak.ZajednickiRok, request.JeDorada)
            : zadatak.ZajednickiRok;

        // 1. Blagovremena predaja
        if (request.StvarnoVremePredaje <= primenljiviRedovniRok)
        {
            return new RezultatProverePredajeDto(
                Prihvacena: true,
                Zakasnela: false,
                StvarnoVremePredaje: request.StvarnoVremePredaje,
                PrimenljiviRedovniRok: primenljiviRedovniRok,
                Kasnjenje: TimeSpan.Zero,
                RazlogOdbijanja: string.Empty
            );
        }

        // 2. Zakašnjenje dozvoljeno i predaja je pre dodatnog datuma
        if (zadatak.DozvoljenoKasnjenje
            && zadatak.DodatniDatumZaKasnjenje.HasValue
            && request.StvarnoVremePredaje <= zadatak.DodatniDatumZaKasnjenje.Value)
        {
            return new RezultatProverePredajeDto(
                Prihvacena: true,
                Zakasnela: true,
                StvarnoVremePredaje: request.StvarnoVremePredaje,
                PrimenljiviRedovniRok: primenljiviRedovniRok,
                Kasnjenje: request.StvarnoVremePredaje - primenljiviRedovniRok,
                RazlogOdbijanja: string.Empty
            );
        }

        // 3. Predaja se odbija
        return new RezultatProverePredajeDto(
            Prihvacena: false,
            Zakasnela: true,
            StvarnoVremePredaje: request.StvarnoVremePredaje,
            PrimenljiviRedovniRok: primenljiviRedovniRok,
            Kasnjenje: request.StvarnoVremePredaje - primenljiviRedovniRok,
            RazlogOdbijanja: "Istekao je primenljivi rok i zakašnjele predaje nisu dozvoljene."
        );
    }
}