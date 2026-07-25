using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ScanUpload.Api.Client.ApiClient;
using ScanUpload.Api.Client.Authentication;
using ScanUpload.Api.Client.Authentication.Keycloak;

namespace ScanUpload.Api.Client.Extensions
{
    /// <summary>
    /// Dependency-injection helpers for the ScanUpload API client.
    /// </summary>
    public static class ScanUploadApiClientExtensions
    {
        /// <summary>
        /// Registers <see cref="IScanUploadApiClient"/> with a base address resolved
        /// from configuration section <c>ScanUploadApiClient:ScanUploadBaseUrl</c>.
        /// </summary>
        /// <remarks>
        /// This overload also registers a default <see cref="KeycloakOptions"/> bound
        /// from section <c>Keycloak</c> and wires up
        /// <see cref="AuthenticatedHttpClientHandler"/> so every outgoing request
        /// automatically carries a bearer token.
        /// </remarks>
        public static IServiceCollection AddScanUploadApiClient(
            this IServiceCollection services,
            IConfiguration configuration,
            Action<IHttpClientBuilder>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<KeycloakOptions>(configuration.GetSection("Keycloak"));
            services.AddScanUploadKeycloak();

            var apiBaseUrl = configuration["ScanUploadApiClient:ScanUploadBaseUrl"]
                ?? throw new InvalidOperationException(
                    "ScanUploadApiClient:ScanUploadBaseUrl configuration value is missing.");

            services.AddTransient<AuthenticatedHttpClientHandler>();

            var builder = services
                .AddHttpClient<IScanUploadApiClient, ScanUploadApiClient>(client =>
                {
                    client.BaseAddress = new Uri(apiBaseUrl);
                    client.DefaultRequestHeaders.Add("Accept", "application/json");
                    client.Timeout = TimeSpan.FromMinutes(2);
                })
                .AddHttpMessageHandler<AuthenticatedHttpClientHandler>();

            configure?.Invoke(builder);
            return services;
        }

        /// <summary>
        /// Registers <see cref="IScanUploadApiClient"/> with explicit options, useful
        /// when configuration binding is not available.
        /// </summary>
        public static IServiceCollection AddScanUploadApiClient(
            this IServiceCollection services,
            Action<ScanUploadApiClientOptions> configureOptions,
            Action<KeycloakOptions> configureKeycloak,
            Action<IHttpClientBuilder>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configureOptions);
            ArgumentNullException.ThrowIfNull(configureKeycloak);

            services.Configure(configureOptions);
            services.Configure(configureKeycloak);
            services.AddScanUploadKeycloak();

            services.AddTransient<AuthenticatedHttpClientHandler>();

            var builder = services
                .AddHttpClient<IScanUploadApiClient, ScanUploadApiClient>((serviceProvider, client) =>
                {
                    var options = serviceProvider
                        .GetRequiredService<IOptions<ScanUploadApiClientOptions>>()
                        .Value;
                    client.BaseAddress = new Uri(options.ScanUploadBaseUrl);
                    client.DefaultRequestHeaders.Add("Accept", "application/json");
                    client.Timeout = options.ScanUploadRequestTimeout;
                })
                .AddHttpMessageHandler<AuthenticatedHttpClientHandler>();

            configure?.Invoke(builder);
            return services;
        }
    }
}
