namespace WeirdPlaces.Modules.Geo.Contracts;

public sealed record CityRef(int Id, string Slug, string Name, string TimeZone);

public sealed record NeighborhoodRef(int Id, string Slug, string Name);

/// <summary>Public read access to cities and neighborhoods for other modules.</summary>
public interface ICityDirectory
{
    /// <summary>Finds a city that is live (visible to the public) by its slug.</summary>
    Task<CityRef?> FindLiveCityAsync(string slug, CancellationToken cancellationToken = default);

    Task<NeighborhoodRef?> FindNeighborhoodAsync(int cityId, string slug, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<int, NeighborhoodRef>> GetNeighborhoodsAsync(
        IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);
}
