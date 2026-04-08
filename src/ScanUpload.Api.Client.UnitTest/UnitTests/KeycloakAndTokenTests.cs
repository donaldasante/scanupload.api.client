using Microsoft.Extensions.Options;
using ScanUpload.Api.Client.KeycloakIntegration;
using ScanUpload.Api.Client.Proxy;
using ScanUpload.Api.Client.UnitTest.TestDoubles;
using System.Net;
using System.Text;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class KeycloakAndTokenTests
    {
        private static ScanUploadProxyOptions ValidOptions() =>
            new()
            {
                KeycloakServerUrl = "https://kc.local",
                KeycloakRealm = "realm-a",
                KeycloakClientId = "client-a",
                KeycloakClientSecret = "secret-a",
                KeycloakTimeout = TimeSpan.FromSeconds(5),
            };

        [Fact]
        public async Task KeycloakClient_GetClientCredentialsTokenAsync_ReturnsToken_OnSuccess()
        {
            var options = ValidOptions();
            options.KeycloakScope = "openid";
            var json = """{"access_token":"abc","expires_in":300,"token_type":"bearer"}""";

            var handler = new DelegateHttpMessageHandler((request, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                }));

            var sut = new KeycloakClient(Options.Create(options), new HttpClient(handler));

            var result = await sut.GetClientCredentialsTokenAsync();

            Assert.Equal("abc", result.AccessToken);
            Assert.True(result.ReceivedAtUtc <= DateTime.UtcNow);
            Assert.NotNull(handler.LastRequest);
            Assert.NotNull(handler.CapturedRequestBody);
            Assert.Contains("grant_type=client_credentials", handler.CapturedRequestBody);
            Assert.Contains("scope=openid", handler.CapturedRequestBody);
        }

        [Fact]
        public async Task KeycloakClient_GetClientCredentialsTokenAsync_Throws_OnNonSuccessStatus()
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("""{"error":"invalid_client"}"""),
                }));

            var sut = new KeycloakClient(Options.Create(ValidOptions()), new HttpClient(handler));

            var ex = await Assert.ThrowsAsync<KeycloakException>(() => sut.GetClientCredentialsTokenAsync());
            Assert.Equal("keycloak_request_failed", ex.ErrorCode);
            Assert.Equal(400, ex.StatusCode);
        }

        [Fact]
        public async Task KeycloakClient_GetClientCredentialsTokenAsync_Throws_OnInvalidJson()
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{not-json"),
                }));

            var sut = new KeycloakClient(Options.Create(ValidOptions()), new HttpClient(handler));

            var ex = await Assert.ThrowsAsync<KeycloakException>(() => sut.GetClientCredentialsTokenAsync());
            Assert.Equal("invalid_json", ex.ErrorCode);
        }

        [Fact]
        public async Task TokenProvider_GetAccessTokenAsync_UsesCache_WhenStillValid()
        {
            var token = new TokenResponse { AccessToken = "a", ExpiresIn = 3600, ReceivedAtUtc = DateTime.UtcNow };
            var fake = new FakeKeycloakClient(_ => Task.FromResult(token));
            var options = Options.Create(new ScanUploadProxyOptions { KeycloakEarlyRefreshSeconds = 60 });

            using var sut = new TokenProvider(fake, options);

            var t1 = await sut.GetAccessTokenAsync();
            var t2 = await sut.GetAccessTokenAsync();

            Assert.Same(t1, t2);
            Assert.Equal(1, fake.Calls);
        }

        [Fact]
        public async Task TokenProvider_GetAccessTokenAsync_Refreshes_WhenExpiredByMargin()
        {
            var call = 0;
            var fake = new FakeKeycloakClient(_ =>
            {
                call++;
                return Task.FromResult(new TokenResponse
                {
                    AccessToken = $"token-{call}",
                    ExpiresIn = 1,
                    ReceivedAtUtc = DateTime.UtcNow,
                });
            });

            var options = Options.Create(new ScanUploadProxyOptions { KeycloakEarlyRefreshSeconds = 120 });
            using var sut = new TokenProvider(fake, options);

            var first = await sut.GetAccessTokenAsync();
            var second = await sut.GetAccessTokenAsync();

            Assert.NotEqual(first.AccessToken, second.AccessToken);
            Assert.Equal(2, fake.Calls);
        }

        [Fact]
        public void TokenResponse_IsExpired_And_IsSuccess_WorkAsExpected()
        {
            var ok = new TokenResponse
            {
                AccessToken = "abc",
                ExpiresIn = 300,
                ReceivedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            };

            Assert.True(ok.IsSuccess);
            Assert.False(ok.IsExpired(0, ok.ReceivedAtUtc.AddSeconds(299)));
            Assert.True(ok.IsExpired(0, ok.ReceivedAtUtc.AddSeconds(300)));
            Assert.True(ok.IsExpired(120, ok.ReceivedAtUtc.AddSeconds(181)));

            var err = new TokenResponse { AccessToken = "abc", Error = "bad" };
            Assert.False(err.IsSuccess);
        }

        [Fact]
        public void ScanUploadProxyOptions_KeycloakTokenEndpoint_BuildsExpectedUrl()
        {
            var options = new ScanUploadProxyOptions
            {
                KeycloakServerUrl = "https://kc.local/",
                KeycloakRealm = "realm-a",
            };

            Assert.Equal(
                "https://kc.local/realms/realm-a/protocol/openid-connect/token",
                options.KeycloakTokenEndpoint
            );
        }

        [Fact]
        public void ExceptionConstructors_SetProperties()
        {
            var inner = new InvalidOperationException("x");

            var kc = new KeycloakException("code-a", "message-a", 401);
            Assert.Equal("code-a", kc.ErrorCode);
            Assert.Equal(401, kc.StatusCode);

            var px = new ScanUploadProxyException("code-b", "message-b", inner);
            Assert.Equal("code-b", px.ErrorCode);
            Assert.Same(inner, px.InnerException);
        }
    }
}
