using Application.Activities;
using Application.Engagements;
using Domain.Common;
using Domain.Dashboard;

namespace Application.Home;


public sealed class GetHomeOverviewHandler
{
    private readonly IMyOfferingsQuery _myOfferings;
    private readonly IOpenActivityCounter _openActivities;
    private readonly FeatureRegistry _registry;
    private readonly IOpenTaskLinkReader _openTasks;

    public GetHomeOverviewHandler(
        IMyOfferingsQuery myOfferings,
        IOpenActivityCounter openActivities,
        FeatureRegistry registry)
        : this(myOfferings, openActivities, registry, NoOpenTaskLinks.Instance)
    {
    }

    public GetHomeOverviewHandler(
        IMyOfferingsQuery myOfferings,
        IOpenActivityCounter openActivities,
        FeatureRegistry registry,
        IOpenTaskLinkReader openTasks)
    {
        _myOfferings = myOfferings;
        _openActivities = openActivities;
        _registry = registry;
        _openTasks = openTasks;
    }

    public async Task<Result<HomeOverviewDto>> HandleAsync(
     Guid userId,
     CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return Result<HomeOverviewDto>.Failure(HomeErrorCodes.UserRequired, new HomeOverviewDto());
        }

        var offerings = await _myOfferings.HandleAsync(userId, cancellationToken);
        if (!offerings.IsSuccess)
        {
            return Result<HomeOverviewDto>.Failure(offerings.Error, new HomeOverviewDto());
        }

        var mine = offerings.Value is MyOfferingsDto value ? value : new MyOfferingsDto();

        // Izvođenje koje korisnik predaje nema bedž otvorenih obaveza, pa je broj 0.
        var teaching = mine.Teaching
            .Select(row => new HomeOfferingDto(
                row.OfferingId,
                row.CourseName,
                row.AcademicYear,
                row.RoleName,
                0,
                LinksFor(row.OfferingId)))
            .ToArray();

        var enrolled = new List<HomeOfferingDto>(mine.Enrolled.Count);
        foreach (var row in mine.Enrolled)
        {
            var open = await _openActivities.CountOpenAsync(userId, row.OfferingId, cancellationToken);
            if (!open.IsSuccess)
            {
                return Result<HomeOverviewDto>.Failure(open.Error, new HomeOverviewDto());
            }

            var openTasks = await _openTasks.ListForStudentAsync(userId, row.OfferingId, cancellationToken);

            enrolled.Add(new HomeOfferingDto(
                row.OfferingId,
                row.CourseName,
                row.AcademicYear,
                string.Empty,
                open.Value,
                LinksFor(row.OfferingId))
            {
                OpenTasks = openTasks
            });
        }

        return Result<HomeOverviewDto>.Success(new HomeOverviewDto(teaching, enrolled));
    }

    private IReadOnlyList<HomeLinkDto> LinksFor(Guid offeringId)
    {
        var links = new List<HomeLinkDto>
        {
            new("izvodjenje", $"/offerings/{offeringId}")
        };

        foreach (var area in _registry.AvailableAreas.Where(_registry.IsAreaAvailable))
        {
            var segment = area.ToString().ToLowerInvariant();
            links.Add(new HomeLinkDto(segment, $"/offerings/{offeringId}/{segment}"));
        }

        return links;
    }

    private sealed class NoOpenTaskLinks : IOpenTaskLinkReader
    {
        public static readonly NoOpenTaskLinks Instance = new();

        public Task<IReadOnlyList<OpenTaskLinkDto>> ListForStudentAsync(
            Guid studentId,
            Guid offeringId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OpenTaskLinkDto>>(Array.Empty<OpenTaskLinkDto>());
    }
}
