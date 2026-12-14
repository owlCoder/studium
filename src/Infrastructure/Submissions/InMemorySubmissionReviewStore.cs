using Application.Submissions;
using Domain;
using Domain.Results;

namespace Infrastructure.Submissions;

/// <summary>
/// Memorijski adapter za portove pregleda (ST-013), dok se ne povežu
/// evidencije ST-005, ST-006, ST-011, ST-012 i ST-014.
/// </summary>
public sealed class InMemorySubmissionReviewStore :
    IReviewTaskReader, IOfferingStudentReader, ISubmittedWorkReader, IReviewStatusReader, IStaffAccessChecker
{
    private readonly Dictionary<Guid, ReviewTask> _tasks = new();
    private readonly List<(Guid OfferingId, MemberContract Student)> _students = new();
    private readonly List<SubmittedWork> _works = new();
    private readonly Dictionary<Guid, SubmissionStatus> _statuses = new();
    private readonly HashSet<(Guid StaffId, Guid OfferingId)> _staff = new();

    public void AddTask(ReviewTask task) => _tasks.Add(task.TaskId, task);
    public void AddStudent(Guid offeringId, MemberContract student) => _students.Add((offeringId, student));
    public void AddSubmission(SubmittedWork work) => _works.Add(work);
    public void SetStatus(Guid submissionId, SubmissionStatus status) => _statuses[submissionId] = status;
    public void AddStaff(Guid staffId, Guid offeringId) => _staff.Add((staffId, offeringId));

    Task<ReviewTask?> IReviewTaskReader.FindAsync(Guid taskId) =>
        Task.FromResult(_tasks.GetValueOrDefault(taskId));

    public Task<IReadOnlyList<MemberContract>> ListActiveStudentsAsync(Guid offeringId) =>
        Task.FromResult<IReadOnlyList<MemberContract>>(
            _students.Where(s => s.OfferingId == offeringId).Select(s => s.Student).ToList());

    public Task<IReadOnlyList<SubmittedWork>> ListForTaskAsync(Guid taskId) =>
        Task.FromResult<IReadOnlyList<SubmittedWork>>(_works.Where(w => w.TaskId == taskId).ToList());

    Task<SubmittedWork?> ISubmittedWorkReader.FindAsync(Guid submissionId) =>
        Task.FromResult(_works.FirstOrDefault(w => w.SubmissionId == submissionId));

    public Task<Result<IReadOnlyDictionary<Guid, SubmissionStatus>>> GetStatusesAsync(
        IReadOnlyCollection<Guid> submissionIds) =>
        Task.FromResult(Result<IReadOnlyDictionary<Guid, SubmissionStatus>>.Success(
            submissionIds.Distinct().Where(_statuses.ContainsKey).ToDictionary(id => id, id => _statuses[id])));

    public Task<bool> IsStaffAssignedToOfferingAsync(
        Guid staffId,
        Guid offeringId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_staff.Contains((staffId, offeringId)));
}
