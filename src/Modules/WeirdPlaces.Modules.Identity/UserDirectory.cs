using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Identity.Contracts;
using WeirdPlaces.Modules.Identity.Persistence;

namespace WeirdPlaces.Modules.Identity;

internal sealed class UserDirectory(UsersDbContext db) : IUserDirectory
{
    public async Task<IReadOnlyDictionary<Guid, AuthorRef>> GetAuthorsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0) return new Dictionary<Guid, AuthorRef>();

        return await db.Users
            .Where(u => ids.Contains(u.Id))
            .Select(u => new AuthorRef(u.Id, u.DisplayName, u.AvatarUrl))
            .ToDictionaryAsync(a => a.Id, cancellationToken);
    }
}
