namespace Application.Home;


public sealed class HomeOverviewDto
{
    public HomeOverviewDto() { }

    public HomeOverviewDto(IReadOnlyList<HomeOfferingDto> teaching, IReadOnlyList<HomeOfferingDto> enrolled)
    {
        Teaching = teaching;
        Enrolled = enrolled;
    }

    public IReadOnlyList<HomeOfferingDto> Teaching { get; init; } = Array.Empty<HomeOfferingDto>();
    public IReadOnlyList<HomeOfferingDto> Enrolled { get; init; } = Array.Empty<HomeOfferingDto>();
}
