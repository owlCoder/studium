namespace Application.Home;


public sealed class HomeLinkDto
{
    public HomeLinkDto() { }

    public HomeLinkDto(string rel, string href)
    {
        Rel = rel;
        Href = href;
    }

    public string Rel { get; init; } = string.Empty;
    public string Href { get; init; } = string.Empty;
}
