namespace Domain.Users;

public static class EmailFormat
{
    public static bool IsValid(string normalizedEmail)
    {
        if (string.IsNullOrWhiteSpace(normalizedEmail) || normalizedEmail.Any(char.IsWhiteSpace))
        {
            return false;
        }

        return normalizedEmail.Count(c => c == '@') == 1
            && !normalizedEmail.StartsWith('@')
            && !normalizedEmail.EndsWith('@');
    }
}
