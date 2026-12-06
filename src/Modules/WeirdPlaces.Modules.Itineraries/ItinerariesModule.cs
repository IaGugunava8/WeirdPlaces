using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WeirdPlaces.Modules.Itineraries.Endpoints;
using WeirdPlaces.Modules.Itineraries.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Itineraries;

public sealed class ItinerariesModule : IModule
{
    public void Register(IServiceCollection services, IConfiguration configuration) =>
        services.AddModuleDbContext<ItinerariesDbContext>(configuration);

    public void MapEndpoints(IEndpointRouteBuilder api) => ItineraryEndpoints.Map(api);
}
