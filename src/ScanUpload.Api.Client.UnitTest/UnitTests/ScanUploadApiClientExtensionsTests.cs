using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ScanUpload.Api.Client.ApiClient;
using ScanUpload.Api.Client.Authentication;
using ScanUpload.Api.Client.Authentication.Keycloak;
using ScanUpload.Api.Client.Extensions;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class ScanUploadApiClientExtensionsTests
    {
        private static IConfiguration BuildConfiguration(
            string baseUrl = "https://download.local",
            string serverUrl = "https://kc.local",
            string realm = "realm",
            string scope = "scanupload.hub",
            string clientId = "test-client",
            string clientSecret = "test-secret")
        {
            var values = new Dictionary<string, string?>
            {
                ["ScanUploadApiClient:ScanUploadBaseUrl"] = baseUrl,
                ["Keycloak:KeycloakServerUrl"] = serverUrl,
                ["Keycloak:KeycloakRealm"] = realm,
                ["Keycloak:KeycloakScope"] = scope,
                ["Keycloak:KeycloakClientId"] = clientId,
                ["Keycloak:KeycloakClientSecret"] = clientSecret,
            };
            return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        }

        [Fact]
        public void AddScanUploadApiClient_BindsConfiguration_AndRegistersAllServices()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddScanUploadApiClient(BuildConfiguration());

            using var provider = services.BuildServiceProvider();

            Assert.NotNull(provider.GetRequiredService<IScanUploadApiClient>());
            Assert.NotNull(provider.GetRequiredService<IKeycloakClient>());
            Assert.NotNull(provider.GetRequiredService<ITokenProvider>());
            Assert.NotNull(provider.GetRequiredService<AuthenticatedHttpClientHandler>());

            var keycloakOptions = provider.GetRequiredService<
                Microsoft.Extensions.Options.IOptions<KeycloakOptions>>().Value;
            Assert.Equal("https://kc.local", keycloakOptions.KeycloakServerUrl);
            Assert.Equal("realm", keycloakOptions.KeycloakRealm);
            Assert.Equal("scanupload.hub", keycloakOptions.KeycloakScope);
        }

        [Fact]
        public void AddScanUploadApiClient_Throws_WhenBaseUrlMissing()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            var emptyConfig = new ConfigurationBuilder().Build();

            Assert.Throws<InvalidOperationException>(
                () => services.AddScanUploadApiClient(emptyConfig));
        }

        [Fact]
        public void AddScanUploadApiClient_ProgrammaticOverload_AppliesBothOptionBlocks()
        {
            var services = new ServiceCollection();
            services.AddLogging();

            services.AddScanUploadApiClient(
                configureOptions: o => o.ScanUploadBaseUrl = "https://api.local",
                configureKeycloak: o =>
                {
                    o.KeycloakServerUrl = "https://kc.local";
                    o.KeycloakRealm = "realm";
                    o.KeycloakClientId = "id";
                    o.KeycloakClientSecret = "secret";
                });

            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();

            var handler = scope.ServiceProvider.GetRequiredService<AuthenticatedHttpClientHandler>();
            Assert.NotNull(handler);

            var client = scope.ServiceProvider.GetRequiredService<IScanUploadApiClient>();
            Assert.NotNull(client);
        }
    }
}
