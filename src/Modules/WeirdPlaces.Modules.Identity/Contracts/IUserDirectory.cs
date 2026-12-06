namespace WeirdPlaces.Modules.Identity.Contracts;

public sealed record AuthorRef(Guid Id, string DisplayName, string? AvatarUrl);

/// <summary>Public read access to users for other modules (e.g. showing who wrote a collection).</summary>
public interface IUserDirectory
{
    Task<IReadOnlyDictionary<Guid, AuthorRef>> GetAuthorsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}
