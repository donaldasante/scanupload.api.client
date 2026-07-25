using Microsoft.Extensions.Options;
using ScanUpload.Api.Client.Authentication.Keycloak;
using ScanUpload.Api.Client.UnitTest.TestDoubles;
using System.Net;
using System.Text;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class KeycloakClientTests
    {
        private static KeycloakOptions ValidOptions() => new()
        {
            KeycloakServerUrl = "https://kc.local",
            KeycloakRealm = "realm-a",
            KeycloakClientId = "client-a",
            KeycloakClientSecret = "secret-a",
            KeycloakTimeout = TimeSpan.FromSeconds(5),
        };

        [Fact]
        public async Task GetClientCredentialsTokenAsync_ReturnsToken_OnSuccess()
        {
            var options = ValidOptions();
            options.KeycloakScope = "openid";
            var json = """{"access_token":"abc","expires_in":300,"token_type":"bearer"}""";

            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                }));

            var sut = new KeycloakClient(Options.Create(options), new HttpClient(handler));

            var result = await sut.GetClientCredentialsTokenAsync();

            Assert.Equal("abc", result.AccessToken);
            Assert.True(result.ReceivedAtUtc <= DateTime.UtcNow);
            Assert.True(result.IsSuccess);

            Assert.NotNull(handler.LastRequest);
            Assert.NotNull(handler.CapturedRequestBody);
            Assert.Contains("grant_type=client_credentials", handler.CapturedRequestBody);
            Assert.Contains("client_id=client-a", handler.CapturedRequestBody);
            Assert.Contains("client_secret=secret-a", handler.CapturedRequestBody);
            Assert.Contains("scope=openid", handler.CapturedRequestBody);

            Assert.Equal(
                new Uri("https://kc.local/realms/realm-a/protocol/openid-connect/token"),
                handler.LastRequest!.RequestUri);
        }

        [Fact]
        public async Task GetClientCredentialsTokenAsync_OmitsScope_WhenNotConfigured()
        {
            var options = ValidOptions();
            options.KeycloakScope = null;
            var json = """{"access_token":"abc","expires_in":300}""";

            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                }));

            var sut = new KeycloakClient(Options.Create(options), new HttpClient(handler));

            await sut.GetClientCredentialsTokenAsync();

            Assert.NotNull(handler.CapturedRequestBody);
            Assert.DoesNotContain("scope=", handler.CapturedRequestBody);
        }

        [Fact]
        public async Task GetClientCredentialsTokenAsync_Throws_OnNonSuccessStatus()
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("""{"error":"invalid_client"}"""),
                }));

            var sut = new KeycloakClient(Options.Create(ValidOptions()), new HttpClient(handler));

            var ex = await Assert.ThrowsAsync<KeycloakException>(
                () => sut.GetClientCredentialsTokenAsync());
            Assert.Equal("keycloak_request_failed", ex.ErrorCode);
            Assert.Equal(400, ex.StatusCode);
        }

        [Fact]
        public async Task GetClientCredentialsTokenAsync_Throws_OnInvalidJson()
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{not-json"),
                }));

            var sut = new KeycloakClient(Options.Create(ValidOptions()), new HttpClient(handler));

            var ex = await Assert.ThrowsAsync<KeycloakException>(
                () => sut.GetClientCredentialsTokenAsync());
            Assert.Equal("invalid_json", ex.ErrorCode);
        }

        [Fact]
        public async Task GetClientCredentialsTokenAsync_Throws_OnHttpException()
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                throw new HttpRequestException("boom"));

            var sut = new KeycloakClient(Options.Create(ValidOptions()), new HttpClient(handler));

            var ex = await Assert.ThrowsAsync<KeycloakException>(
                () => sut.GetClientCredentialsTokenAsync());
            Assert.Equal("http_request_failed", ex.ErrorCode);
        }

        [Fact]
        public async Task GetClientCredentialsTokenAsync_Throws_OnTimeout()
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                throw new TaskCanceledException("timeout"));

            var sut = new KeycloakClient(Options.Create(ValidOptions()), new HttpClient(handler));

            var ex = await Assert.ThrowsAsync<KeycloakException>(
                () => sut.GetClientCredentialsTokenAsync());
            Assert.Equal("request_timeout", ex.ErrorCode);
        }

        [Theory]
        [InlineData("", "realm", "id", "secret", "KeycloakServerUrl")]
        [InlineData("https://kc", "", "id", "secret", "KeycloakRealm")]
        [InlineData("https://kc", "realm", "", "secret", "KeycloakClientId")]
        [InlineData("https://kc", "realm", "id", "", "KeycloakClientSecret")]
        public void Constructor_ValidatesRequiredOptions(
            string serverUrl, string realm, string clientId, string clientSecret, string expectedField)
        {
            var options = new KeycloakOptions
            {
                KeycloakServerUrl = serverUrl,
                KeycloakRealm = realm,
                KeycloakClientId = clientId,
                KeycloakClientSecret = clientSecret,
            };

            var ex = Assert.Throws<InvalidOperationException>(
                () => new KeycloakClient(Options.Create(options)));
            Assert.Contains(expectedField, ex.Message);
        }

        [Fact]
        public void KeycloakTokenEndpoint_BuildsExpectedUrl()
        {
            var options = new KeycloakOptions
            {
                KeycloakServerUrl = "https://kc.local/",
                KeycloakRealm = "realm-a",
            };

            Assert.Equal(
                "https://kc.local/realms/realm-a/protocol/openid-connect/token",
                options.KeycloakTokenEndpoint);
        }
    }
}
