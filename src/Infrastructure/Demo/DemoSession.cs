using System.Security.Cryptography;
using Infrastructure.Identity;

namespace Infrastructure.Demo;

public static class DemoSession
{
    public static string StartForDemoStudent(InMemorySessionReader sessions, InMemoryAccountStatusReader accounts) => StartFor(DemoData.DemoStudentId, sessions, accounts);

    
    public static string StartForDemoTeacher(InMemorySessionReader sessions, InMemoryAccountStatusReader accounts) => StartFor(DemoData.DemoTeacherId, sessions, accounts);

    
    public static string StartForDemoAssistant(InMemorySessionReader sessions, InMemoryAccountStatusReader accounts) => StartFor(DemoData.DemoAssistantId, sessions, accounts);

    private static string StartFor(Guid userId, InMemorySessionReader sessions, InMemoryAccountStatusReader accounts)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        accounts.Activate(userId);
        sessions.Register(token, userId);

        return token;
    }
}
