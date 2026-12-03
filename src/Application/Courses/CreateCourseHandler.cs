using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

public sealed class CreateCourseHandler
{
    private readonly ICourseCreationRepository _repository;

    public CreateCourseHandler(ICourseCreationRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> HandleAsync(
        CreateCourseCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Code))
            return Result<Guid>.Failure("Oznaka predmeta je obavezna.");

        if (string.IsNullOrWhiteSpace(command.Name))
            return Result<Guid>.Failure("Naziv predmeta je obavezan.");

        string normalizedCode = command.Code.Trim().ToUpperInvariant();

        if (await _repository.ExistsByCodeAsync(normalizedCode, cancellationToken))
        {
            return Result<Guid>.Failure(
                $"Predmet sa oznakom '{normalizedCode}' već postoji.");
        }

        var course = new Course(
            Guid.NewGuid(),
            normalizedCode,
            command.Name,
            command.Description);

        var addResult = await _repository.AddAsync(course, cancellationToken);

        if (addResult.IsFailure)
            return Result<Guid>.Failure(addResult.Error);

        return Result<Guid>.Success(course.Id);
    }
}
