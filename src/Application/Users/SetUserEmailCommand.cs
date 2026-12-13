namespace Application.Users;

public sealed record SetUserEmailCommand(
    Guid UserId,
    string Email);
