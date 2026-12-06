using MediatR;
using Studium.Domain.ST015.Repositories;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Studium.Application.ST015.Queries;

public class GetPrimenljiviRokQueryHandler : IRequestHandler<GetPrimenljiviRokQuery, PrimenljiviRokDto>
{
    private readonly IRokoviRepository _repository;

    public GetPrimenljiviRokQueryHandler(IRokoviRepository repository)
    {
        _repository = repository;
    }

    public async Task<PrimenljiviRokDto> Handle(GetPrimenljiviRokQuery request, CancellationToken cancellationToken)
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
            throw new UnauthorizedAccessException("Student nema pravo da vidi rok drugog studenta.");
        }

        var zadatak = await _repository.GetZadatakAsync(request.ZadatakId, cancellationToken)
            ?? throw new ArgumentException($"Zadatak sa ID {request.ZadatakId} nije pronađen.");

        var studentRok = await _repository.GetStudentRokAsync(request.StudentId, request.ZadatakId, cancellationToken);

        var primenljiviRedovniRok = studentRok != null
            ? studentRok.IzracunajPrimenljiviRok(zadatak.ZajednickiRok, request.JeDorada)
            : zadatak.ZajednickiRok;

        return new PrimenljiviRokDto(
            PrimenljiviRedovniRok: primenljiviRedovniRok,
            DozvoljenoKasnjenje: zadatak.DozvoljenoKasnjenje,
            DodatniDatumZaKasnjenje: zadatak.DodatniDatumZaKasnjenje,
            ZaDoradu: request.JeDorada
        );
    }
}