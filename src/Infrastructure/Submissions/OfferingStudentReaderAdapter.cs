using Application.Interfaces;
using Application.Submissions;
using Domain;

namespace Infrastructure.Submissions;

public interface IStudentNameReader
{
    string? FindFullName(Guid studentId);
}

public sealed class InMemoryStudentNameReader : IStudentNameReader
{
    private readonly Dictionary<Guid, string> _names = new();

    public void SetName(Guid studentId, string fullName)
    {
        _names[studentId] = fullName;
    }

    public string? FindFullName(Guid studentId)
    {
        return _names.TryGetValue(studentId, out var name) ? name : null;
    }
}

public sealed class OfferingStudentReaderAdapter : IOfferingStudentReader
{
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IStudentNameReader _studentNameReader;

    public OfferingStudentReaderAdapter(
        IEnrollmentRepository enrollmentRepository,
        IStudentNameReader studentNameReader)
    {
        _enrollmentRepository = enrollmentRepository ?? throw new ArgumentNullException(nameof(enrollmentRepository));
        _studentNameReader = studentNameReader ?? throw new ArgumentNullException(nameof(studentNameReader));
    }

    public async Task<IReadOnlyList<MemberContract>> ListActiveStudentsAsync(Guid offeringId)
    {
        var enrollments = await _enrollmentRepository.GetEnrollmentsByOfferingAsync(offeringId);

        return enrollments
            .Where(e => e.IsActive)
            .Select(e =>
            {
                var fullName = _studentNameReader.FindFullName(e.StudentId)
                    ?? $"Student ({e.StudentId})";

                return new MemberContract(e.StudentId, fullName, "Student");
            })
            .ToList();
    }
}