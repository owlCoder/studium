using System.Runtime.InteropServices;
using Domain.Common;

namespace Infrastructure.Persistence;

internal static class SqliteDirectory
{
    public static Result EnsureExists(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
        {
            return Result.Failure("Putanja direktorijuma nije zadata.");
        }

        if (Directory.Exists(directory))
        {
            return Result.Success();
        }

        var parent = Path.GetDirectoryName(directory) ?? string.Empty;

        if (string.IsNullOrWhiteSpace(parent) || parent == directory)
        {
            return Result.Failure(
                "Direktorijum baze nije dostupan.");
        }

        var parentResult = EnsureExists(parent);

        if (parentResult.IsFailure)
        {
            return parentResult;
        }

        var created = false;

        if (OperatingSystem.IsWindows())
        {
            created = CreateDirectoryWindows(directory, IntPtr.Zero);
        }
        else if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            created = CreateDirectoryUnix(directory, 0x1ED) == 0;
        }

        return created || Directory.Exists(directory)
            ? Result.Success()
            : Result.Failure("Direktorijum baze nije moguće kreirati.");
    }

    [DllImport("kernel32.dll",
        EntryPoint = "CreateDirectoryW",
        CharSet = CharSet.Unicode,
        SetLastError = true,
        ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateDirectoryWindows(
        string path, IntPtr securityAttributes);

    [DllImport("libc", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int CreateDirectoryUnix(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string path,
        uint mode);
}
