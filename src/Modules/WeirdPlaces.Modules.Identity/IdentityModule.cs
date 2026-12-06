using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WeirdPlaces.Modules.Identity.Contracts;
using WeirdPlaces.Modules.Identity.Persistence;
using WeirdPlaces.SharedKernel;

namespace WeirdPlaces.Modules.Identity;

public sealed class IdentityModule : IModule
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<UsersDbContext>(configuration);
        services.AddScoped<IUserDirectory, UserDirectory>();
    }

    // No public endpoints yet: sign-in and accounts arrive with community features.
    public void MapEndpoints(IEndpointRouteBuilder api) { }
}
