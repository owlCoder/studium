using Application.Users;
using Domain.Common;
using Infrastructure.Security;
using Infrastructure.Users;

namespace Api.Users;

/// <summary>ST-002: heširanje lozinki i izbor skladišta korisnika (ADR-0009).</summary>
public static class UserStorageExtensions
{
    /// <summary>
    /// Sa podešavanjem "Users:JsonFilePath" nalozi se čuvaju u JSON fajlu; bez njega ostaju u memoriji.
    /// </summary>
    public static Result AddUserStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        if (configuration["Users:JsonFilePath"] is not string path || string.IsNullOrWhiteSpace(path))
        {
            services.AddSingleton<IUserRepository>(_ => new InMemoryUserRepository(DemoUsers.Seed()));
            return Result.Success();
        }

        var opened = JsonUserRepository.Open(path, DemoUsers.Seed());
        if (opened.Value is not JsonUserRepository repository)
        {
            return Result.Failure($"Skladište korisnika '{path}' nije učitano ({opened.Error}).");
        }

        services.AddSingleton<IUserRepository>(repository);
        return Result.Success();
    }
}
