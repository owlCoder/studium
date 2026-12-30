using Domain.Common;

namespace Infrastructure.Persistence;

public static class StudiumDatabasePath
{
    public static Result<string> FindRepositoryRoot()
    {
        var directory = Path.TrimEndingDirectorySeparator(
            AppContext.BaseDirectory);

        while (!string.IsNullOrWhiteSpace(directory))
        {
            if (File.Exists(Path.Combine(directory, "Solution.sln")))
            {
                return Result<string>.Success(directory);
            }

            directory = Path.GetDirectoryName(directory) ?? string.Empty;
        }

        return Result<string>.Failure(
            "Koren repozitorijuma nije pronađen.", string.Empty);
    }

    public static Result<string> Resolve(string configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return Result<string>.Failure(
                "Putanja do baze nije podešena.", string.Empty);
        }

        if (configuredPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            return Result<string>.Failure(
                "Putanja do baze nije ispravna.", string.Empty);
        }

        var path = configuredPath.Trim().Replace(
            Path.AltDirectorySeparatorChar,
            Path.DirectorySeparatorChar);

        if (Path.IsPathFullyQualified(path))
        {
            return Result<string>.Success(path);
        }

        if (Path.IsPathRooted(path))
        {
            return Result<string>.Failure(
                "Putanja do baze nije potpuna.", string.Empty);
        }

        var root = FindRepositoryRoot();

        if (root.IsFailure)
        {
            return Result<string>.Failure(
                root.Error, string.Empty);
        }

        return Result<string>.Success(
            Path.Combine(root.Value!, path));
    }

    public static Result<string> ResolveConnectionString(
    string connectionString)
    {
        const string prefix = "Data Source=";

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return Result<string>.Failure(
                "ConnectionStrings:Studium nije podešen.",
                string.Empty);
        }

        var value = connectionString.Trim();

        if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Result<string>.Failure(
                "Connection string mora sadržati Data Source.",
                string.Empty);
        }

        var path = value[prefix.Length..].Trim();

        if (path.Contains(';'))
        {
            return Result<string>.Failure(
                "Očekuje se samo putanja do SQLite baze.",
                string.Empty);
        }

        return Resolve(path);
    }
}
