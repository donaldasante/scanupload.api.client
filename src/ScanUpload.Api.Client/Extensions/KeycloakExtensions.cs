using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ScanUpload.Api.Client.Authentication.Keycloak;

namespace ScanUpload.Api.Client.Extensions
{
    /// <summary>
    /// Dependency-injection helpers for the Keycloak token-acquisition pipeline.
    /// </summary>
    public static class KeycloakExtensions
    {
        /// <summary>
        /// Registers <see cref="IKeycloakClient"/>, <see cref="ITokenProvider"/>, and the
        /// underlying <see cref="HttpClient"/> using the supplied configuration action.
        /// </summary>
        public static IServiceCollection AddScanUploadKeycloak(
            this IServiceCollection services,
            Action<KeycloakOptions> configureOptions,
            Action<IHttpClientBuilder>? configure = null
        )
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configureOptions);

            services.Configure(configureOptions);

            var builder = services
                .AddHttpClient<KeycloakClient>((serviceProvider, client) =>
                {
                    var options = serviceProvider
                        .GetRequiredService<IOptions<KeycloakOptions>>()
                        .Value;
                    client.Timeout = options.KeycloakTimeout;
                })
                .SetHandlerLifetime(TimeSpan.FromMinutes(10));

            services.TryAddSingleton<IKeycloakClient>(sp =>
                ActivatorUtilities.CreateInstance<KeycloakClient>(sp));
            services.TryAddSingleton<ITokenProvider, TokenProvider>();

            configure?.Invoke(builder);
            return services;
        }

        /// <summary>
        /// Registers <see cref="IKeycloakClient"/> and <see cref="ITokenProvider"/>
        /// assuming <see cref="KeycloakOptions"/> has already been bound via
        /// <c>services.Configure&lt;KeycloakOptions&gt;(...)</c>.
        /// </summary>
        public static IServiceCollection AddScanUploadKeycloak(
            this IServiceCollection services,
            Action<IHttpClientBuilder>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(services);

            var builder = services
                .AddHttpClient<KeycloakClient>((serviceProvider, client) =>
                {
                    var options = serviceProvider
                        .GetRequiredService<IOptions<KeycloakOptions>>()
                        .Value;
                    client.Timeout = options.KeycloakTimeout;
                })
                .SetHandlerLifetime(TimeSpan.FromMinutes(10));

            services.TryAddSingleton<IKeycloakClient>(sp =>
                ActivatorUtilities.CreateInstance<KeycloakClient>(sp));
            services.TryAddSingleton<ITokenProvider, TokenProvider>();

            configure?.Invoke(builder);
            return services;
        }
    }
}
