using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WeirdPlaces.Modules.Collections.Endpoints;
using WeirdPlaces.Modules.Collections.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Collections;

public sealed class CollectionsModule : IModule
{
    public void Register(IServiceCollection services, IConfiguration configuration) =>
        services.AddModuleDbContext<CollectionsDbContext>(configuration);

    public void MapEndpoints(IEndpointRouteBuilder api) => CollectionEndpoints.Map(api);
}
