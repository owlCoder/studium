using Application.Announcements;
using Application.Users;
using Domain.Users;

namespace Infrastructure.Announcements;

/// <summary>
/// US-8.9: ime autora iz korisničkih naloga. <see cref="IUserRepository.GetByIdAsync"/> je port drugog tima
/// koji za nepoznat nalog ne vraća korisnika; to se ovde, na granici, pretvara u <see cref="AnnouncementAuthor.Unknown"/>.
/// </summary>
public sealed class UserAnnouncementAuthorNames : IAnnouncementAuthorNames
{
    private readonly IUserRepository _users;

    public UserAnnouncementAuthorNames(IUserRepository users)
    {
        _users = users;
    }

    public async Task<string> NameOfAsync(Guid authorId, CancellationToken cancellationToken = default)
    {
        var name = await _users.GetByIdAsync(authorId, cancellationToken) is User user
            ? $"{user.FirstName} {user.LastName}".Trim()
            : string.Empty;

        return name.Length > 0 ? name : AnnouncementAuthor.Unknown;
    }
}
