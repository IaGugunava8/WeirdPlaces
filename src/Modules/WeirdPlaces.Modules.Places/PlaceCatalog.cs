using Microsoft.EntityFrameworkCore;
using WeirdPlaces.Modules.Places.Contracts;
using WeirdPlaces.Modules.Places.Domain;
using WeirdPlaces.Modules.Places.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Places;

internal sealed class PlaceCatalog(PlacesDbContext db, IMediaUrlBuilder media) : IPlaceCatalog
{
    public async Task<IReadOnlyDictionary<Guid, PlaceSummary>> GetPublishedSummariesAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0) return new Dictionary<Guid, PlaceSummary>();

        var rows = await db.Places
            .Where(p => ids.Contains(p.Id) && p.Status == PlaceStatus.Published)
            .Select(PlaceProjections.SummaryRow)
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(r => r.Id, r => r.ToSummary(media));
    }
}
