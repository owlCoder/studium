using System.Net.Http.Headers;
using Application.Users;
using Domain.Users;
using Infrastructure.Identity;
using Infrastructure.Users;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Tests.Courses.Access;

/// <summary>ST-003: aplikacija sa zadatim nalozima i pravim sesijama.</summary>
internal static class CatalogAccessFixture
{
    public static User NewUser(UserRole role, bool activated = true)
    {
        var user = User.Create(Guid.NewGuid(), "Test", "Korisnik", $"test.{Guid.NewGuid():N}", role).Value!;

        if (activated)
            user.Activate(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

        return user;
    }

    public static WebApplicationFactory<Program> CreateFactory(params User[] users)
    {
        var repository = new InMemoryUserRepository(users);

        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // Development: i demo šema (X-Demo-UserId) je uključena, pa testovi proveravaju da je katalog ne prihvata.
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IUserRepository>();
                services.AddSingleton<IUserRepository>(repository);
            });
        });
    }

    public static HttpClient ClientFor(WebApplicationFactory<Program> factory, User user)
    {
        var token = Guid.NewGuid().ToString("N");
        factory.Services.GetRequiredService<JsonSessionReader>().Register(token, user.Id);

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }
}
