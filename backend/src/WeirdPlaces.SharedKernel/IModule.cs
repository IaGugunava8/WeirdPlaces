using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace WeirdPlaces.SharedKernel;

/// <summary>
/// A self-contained slice of the monolith. Each module registers its own services and
/// endpoints, owns its own SQL schema and DbContext, and talks to other modules only through
/// their public <c>Contracts</c> namespace.
/// </summary>
public interface IModule
{
    void Register(IServiceCollection services, IConfiguration configuration);

    void MapEndpoints(IEndpointRouteBuilder api);
}
