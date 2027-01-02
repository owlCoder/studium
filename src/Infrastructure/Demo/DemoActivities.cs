using Domain.Activities;
using Domain.Assignments;
using Application.Assignments;
using Domain.Results;
using Infrastructure.Activities;
using Infrastructure.Dashboard;

namespace Infrastructure.Demo;

/// <summary>US-7.3, US-7.10: demo aktivnosti na ERS izvođenju (objavljen zadatak i nacrt).</summary>
public static class DemoActivities
{
    public static readonly Guid ErsOfferingId = Guid.Parse("33333333-0000-0000-0000-000000000001");
    public static readonly Guid PublishedAssignmentId = Guid.Parse("66666666-0000-0000-0000-000000000001");
    public static readonly Guid DraftAssignmentId = Guid.Parse("66666666-0000-0000-0000-000000000002");

    public static void Seed(InMemoryActivityStore store, TimeProvider time)
    {
        var now = time.GetUtcNow();

        store.AddActivity(new Activity(PublishedAssignmentId, ErsOfferingId, SupportedFeatures.Assignment,
            isPublished: true, deadline: now.AddDays(7)));
        store.AddActivity(new Activity(DraftAssignmentId, ErsOfferingId, SupportedFeatures.Assignment,
            isPublished: false, deadline: now.AddDays(14)));
    }

    // API koristi ST-011 kao izvor zadataka; stari Seed ostaje za postojeće
    // izolovane scenarije ST-007. Dve evidencije se u API-ju ne pune paralelno.
    public static async Task<Result> SeedAssignmentsAsync(IAssignmentRepository store, TimeProvider time)
    {
        var now = time.GetUtcNow();
        var published = Assignment.CreateDraft(PublishedAssignmentId, ErsOfferingId,
            "Demo objavljen zadatak", "Demo opis", "Demo uputstvo", now.AddDays(7));
        var draft = Assignment.CreateDraft(DraftAssignmentId, ErsOfferingId,
            "Demo nacrt", null, null, null);
        if (!published.IsSuccess)
            return Result.Failure(published.Error);
        if (!draft.IsSuccess)
            return Result.Failure(draft.Error);

        var error = published.Value.Publish();
        if (error is not null)
            return Result.Failure(new("DemoAssignmentPublicationFailed", error));

        await store.SaveAsync(published.Value);
        await store.SaveAsync(draft.Value);
        return Result.Success();
    }
}
