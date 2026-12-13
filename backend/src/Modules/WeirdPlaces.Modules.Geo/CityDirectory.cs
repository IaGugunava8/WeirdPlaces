using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WeirdPlaces.Modules.Geo.Contracts;
using WeirdPlaces.Modules.Geo.Persistence;

namespace WeirdPlaces.Modules.Geo;

internal sealed class CityDirectory(GeoDbContext db, IMemoryCache cache) : ICityDirectory
{
    // Cities and neighborhoods change rarely and are looked up on nearly every request.
    private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(10);

    public Task<CityRef?> FindLiveCityAsync(string slug, CancellationToken cancellationToken = default) =>
        cache.GetOrCreateAsync($"geo:city:{slug.ToLowerInvariant()}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheFor;
            return db.Cities
                .Where(c => c.Slug == slug && c.IsLive)
                .Select(c => new CityRef(c.Id, c.Slug, c.Name, c.TimeZone))
                .FirstOrDefaultAsync(cancellationToken);
        });

    public Task<NeighborhoodRef?> FindNeighborhoodAsync(int cityId, string slug, CancellationToken cancellationToken = default) =>
        cache.GetOrCreateAsync($"geo:neighborhood:{cityId}:{slug.ToLowerInvariant()}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheFor;
            return db.Neighborhoods
                .Where(n => n.CityId == cityId && n.Slug == slug)
                .Select(n => new NeighborhoodRef(n.Id, n.Slug, n.Name))
                .FirstOrDefaultAsync(cancellationToken);
        });

    public async Task<IReadOnlyDictionary<int, NeighborhoodRef>> GetNeighborhoodsAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0) return new Dictionary<int, NeighborhoodRef>();

        return await db.Neighborhoods
            .Where(n => ids.Contains(n.Id))
            .Select(n => new NeighborhoodRef(n.Id, n.Slug, n.Name))
            .ToDictionaryAsync(n => n.Id, cancellationToken);
    }
}
