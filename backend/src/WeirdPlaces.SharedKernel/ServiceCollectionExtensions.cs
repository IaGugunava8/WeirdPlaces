using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace WeirdPlaces.SharedKernel;

public static class ServiceCollectionExtensions
{
    public const string ConnectionStringName = "WeirdPlaces";

    public static IServiceCollection AddSharedKernel(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.TryAddSingleton<IMediaUrlBuilder, MediaUrlBuilder>();
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }

    /// <summary>
    /// Registers a module's DbContext against the shared database. The schema itself is owned by
    /// the SQL scripts in /database (applied by WeirdPlaces.Migrator), not by EF migrations.
    /// Queries are no-tracking by default; write paths opt in with AsTracking().
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services, IConfiguration configuration)
        where TContext : DbContext
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is not configured. " +
                $"Set it with: dotnet user-secrets set \"ConnectionStrings:{ConnectionStringName}\" \"<connection string>\"");
        }

        services.AddDbContext<TContext>(options => options
            .UseSqlServer(connectionString, sql => sql.UseNetTopologySuite())
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));

        return services;
    }
}
