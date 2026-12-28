using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DevTunnels.Client.DependencyInjection;

/// <summary>Registers the dev tunnels client.</summary>
public static class DevTunnelsServiceCollectionExtensions
{
    /// <summary>Adds one <see cref="IDevTunnelsClient"/> for the whole application.</summary>
    /// <param name="services">The services to add it to.</param>
    /// <param name="configure">Changes the options.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddDevTunnelsClient(
        this IServiceCollection services,
        Action<DevTunnelsClientOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        OptionsBuilder<DevTunnelsClientOptions> options =
            services.AddOptions<DevTunnelsClientOptions>();
        if (configure is not null)
        {
            _ = options.Configure(configure);
        }

        services.TryAddSingleton<IDevTunnelsClient>(static provider => new DevTunnelsClient(
            provider.GetRequiredService<IOptions<DevTunnelsClientOptions>>().Value,
            provider.GetService<ILogger<DevTunnelsClient>>(),
            provider.GetService<TimeProvider>()
        ));
        return services;
    }
}
