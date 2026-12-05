using System.Net;
using Application.ContentAudience;
using Infrastructure.Demo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NUnit.Framework;
using static Tests.Api.Sprint2TestSupport;

namespace Tests.Api;

public abstract class AudienceEndpointTestBase
{
    protected readonly Guid _content = Guid.NewGuid();
    protected readonly Guid _instructor = Guid.NewGuid();
    protected FakeAudienceLookup _lookup = null!;

    [SetUp]
    public void SetUp()
    {
        _lookup = new FakeAudienceLookup();
        _lookup.ContentToExecution[_content] = DemoData.ErsCourseId;
        _lookup.Editors.Add((_content, _instructor));
    }

    protected Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> CreateFactory()
    {
        return ApiTestHost.Create("Development", Combine(
            UseGroups(ExtendedGroups()),
            services =>
            {
                services.RemoveAll<IContentLookupForAudience>();
                services.AddSingleton<IContentLookupForAudience>(_lookup);
            }));
    }

    protected string Url => $"/contents/{_content}/target-audience";

    protected static object Groups(params Guid[] ids) =>
        new { IsForWholeCourseExecution = false, TargetGroupIds = ids.ToList() };

    protected static object Whole() =>
        new { IsForWholeCourseExecution = true, TargetGroupIds = new List<Guid>() };

    protected async Task<HttpResponseMessage> SetAsync(HttpClient client, object body) =>
        await client.SendAsync(AsUser(HttpMethod.Post, Url, _instructor, body));

    protected async Task<System.Text.Json.JsonDocument> GetAudienceAsync(HttpClient client)
    {
        var response = await client.SendAsync(AsUser(HttpMethod.Get, Url, _instructor));
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return await ReadJsonAsync(response);
    }

    protected static List<Guid> GroupIds(System.Text.Json.JsonElement root) =>
        root.GetProperty("targetGroupIds").EnumerateArray().Select(e => e.GetGuid()).ToList();
}