using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Contributions;

namespace Infrastructure.Contributions;

public sealed class InMemoryTeamMembershipReader : ITeamMembershipReader
{
    private readonly object _gate = new();
    private readonly HashSet<(Guid StudentId, Guid TaskId)> _memberships = new();

    public InMemoryTeamMembershipReader AddMember(Guid studentId, Guid taskId)
    {
        lock (_gate)
            _memberships.Add((studentId, taskId));
        return this;
    }

    public bool IsTeamMember(Guid studentId, Guid taskId)
    {
        lock (_gate)
            return _memberships.Contains((studentId, taskId));
    }

    /// <summary>Demo: demo student je član tima za sva njegova demo zaduženja iz <see cref="DemoContributions"/>.</summary>
    public static InMemoryTeamMembershipReader ForDemo() =>
        new InMemoryTeamMembershipReader()
            .AddMember(DemoContributions.DemoStudentId, DemoContributions.TaskSearchCourses)
            .AddMember(DemoContributions.DemoStudentId, DemoContributions.TaskDisplay)
            .AddMember(DemoContributions.DemoStudentId, DemoContributions.TaskTests)
            .AddMember(DemoContributions.OtherStudentId, DemoContributions.TaskEnterTasks);
}
