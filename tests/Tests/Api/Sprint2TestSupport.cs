using System.Net.Http.Json;
using System.Text.Json;
using Application;
using Application.Groups;
using Domain.Entities;
using Infrastructure;
using Infrastructure.Demo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;

namespace Tests.Api;

internal static class Sprint2TestSupport
{
    public static readonly Guid SecondLecturesGroupId = Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1");
    public static readonly Guid SecondExercisesGroupId = Guid.Parse("b1b1b1b1-b1b1-b1b1-b1b1-b1b1b1b1b1b1");
    public static readonly Guid ForeignCourseGroupId = Guid.Parse("f1f1f1f1-f1f1-f1f1-f1f1-f1f1f1f1f1f1");
    public static readonly Guid ForeignCourseId = Guid.Parse("99999999-9999-9999-9999-999999999999");
    public static readonly Guid ThirdStudentId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    public static Group[] ExtendedGroups()
    {
        return DemoData.CreateGroups()
            .Concat(new[]
            {
                new Group { Id = SecondLecturesGroupId, Name = "Grupa 3", Type = GroupType.Predavanja, CourseId = DemoData.ErsCourseId },
                new Group { Id = SecondExercisesGroupId, Name = "Grupa 4", Type = GroupType.Vezbe, CourseId = DemoData.ErsCourseId },
                new Group { Id = ForeignCourseGroupId, Name = "Grupa tudjeg predmeta", Type = GroupType.Predavanja, CourseId = ForeignCourseId }
            })
            .ToArray();
    }

    public static Action<IServiceCollection> UseGroups(params Group[] groups)
    {
        return services =>
        {
            services.RemoveAll<IGroupRepository>();
            services.AddSingleton<IGroupRepository>(new InMemoryGroupRepository(groups));
        };
    }

    public static Action<IServiceCollection> UseStudents(IEnumerable<Guid> activeStudentIds, IEnumerable<Guid>? inactiveStudentIds = null)
    {
        var students = activeStudentIds.ToDictionary(id => id, _ => true);

        foreach (var id in inactiveStudentIds ?? Enumerable.Empty<Guid>())
        {
            students[id] = false;
        }

        return services =>
        {
            services.RemoveAll<IStudentLookup>();
            services.AddSingleton<IStudentLookup>(new DemoStudentLookup(students));
        };
    }

    public static Action<IServiceCollection> Combine(params Action<IServiceCollection>[] configurations)
    {
        return services =>
        {
            foreach (var configure in configurations)
            {
                configure(services);
            }
        };
    }

    public static Action<IServiceCollection> Standard()
    {
        return Combine(
            UseGroups(ExtendedGroups()),
            UseStudents(new[] { DemoData.ActiveStudentId, ThirdStudentId }, new[] { DemoData.InactiveStudentId }));
    }

    public static HttpRequestMessage Request(
        HttpMethod method,
        string url,
        object? body = null,
        Guid? userId = null,
        string? role = null,
        Guid? allowedGroup = null)
    {
        var request = new HttpRequestMessage(method, url);

        if (userId != null)
        {
            request.Headers.Add("X-Test-User", userId.Value.ToString());
        }

        if (role != null)
        {
            request.Headers.Add("X-Test-Role", role);
        }

        if (allowedGroup != null)
        {
            request.Headers.Add("X-Test-AllowedGroup", allowedGroup.Value.ToString());
        }

        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    public static HttpRequestMessage AsAdmin(HttpMethod method, string url, object? body = null) =>
        Request(method, url, body, Guid.NewGuid(), ApiTestHost.AdminRoleHeaderValue);

    public static HttpRequestMessage AsGroupOwner(HttpMethod method, string url, Guid groupId, object? body = null) =>
        Request(method, url, body, Guid.NewGuid(), role: null, allowedGroup: groupId);

    public static HttpRequestMessage AsUser(HttpMethod method, string url, Guid userId, object? body = null) =>
        Request(method, url, body, userId);

    public static HttpRequestMessage Anonymous(HttpMethod method, string url, object? body = null) =>
        Request(method, url, body);

    public static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    public static IGroupMembershipRepository Memberships(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory) =>
        factory.Services.GetRequiredService<IGroupMembershipRepository>();

    public static IGroupRepository GroupRepository(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory) =>
        factory.Services.GetRequiredService<IGroupRepository>();

    public static async Task<GroupMembership> SeedMembershipAsync(
        IGroupMembershipRepository repository,
        Guid groupId,
        Guid studentId,
        DateTime start,
        DateTime? end = null)
    {
        var membership = new GroupMembership
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            StudentId = studentId,
            StartDate = start
        };

        var added = await repository.AddAsync(membership, CancellationToken.None);
        Assert.That(added.IsSuccess, Is.True);

        if (end != null)
        {
            Assert.That(membership.Remove(end.Value).IsSuccess, Is.True);
        }

        return membership;
    }
}