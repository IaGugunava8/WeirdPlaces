using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WeirdPlaces.Modules.Geo.Contracts;
using WeirdPlaces.Modules.Geo.Endpoints;
using WeirdPlaces.Modules.Geo.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Geo;

public sealed class GeoModule : IModule
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<GeoDbContext>(configuration);
        services.AddScoped<ICityDirectory, CityDirectory>();
    }

    public void MapEndpoints(IEndpointRouteBuilder api) => CityEndpoints.Map(api);
}
