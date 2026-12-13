using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WeirdPlaces.Modules.Places.Contracts;
using WeirdPlaces.Modules.Places.Endpoints;
using WeirdPlaces.Modules.Places.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Places;

public sealed class PlacesModule : IModule
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<PlacesDbContext>(configuration);
        services.AddScoped<IPlaceCatalog, PlaceCatalog>();
    }

    public void MapEndpoints(IEndpointRouteBuilder api) => PlaceEndpoints.Map(api);
}
