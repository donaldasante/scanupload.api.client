using ScanUpload.Api.Client.Authentication;
using ScanUpload.Api.Client.Authentication.Keycloak;
using ScanUpload.Api.Client.UnitTest.TestDoubles;
using System.Net;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class AuthenticatedHttpClientHandlerTests
    {
        [Fact]
        public async Task AddsBearerToken_FromTokenProvider()
        {
            var provider = new FakeTokenProvider(new TokenResponse { AccessToken = "token-123" });
            var inner = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));

            var sut = new AuthenticatedHttpClientHandler(provider) { InnerHandler = inner };
            var invoker = new HttpMessageInvoker(sut);

            _ = await invoker.SendAsync(
                new HttpRequestMessage(HttpMethod.Get, "https://test.local"),
                CancellationToken.None);

            Assert.NotNull(inner.LastRequest);
            Assert.Equal("Bearer", inner.LastRequest!.Headers.Authorization?.Scheme);
            Assert.Equal("token-123", inner.LastRequest.Headers.Authorization?.Parameter);
        }

        [Fact]
        public async Task ThrowsArgumentNullException_OnNullTokenProvider()
        {
            Assert.Throws<ArgumentNullException>(() => new AuthenticatedHttpClientHandler(null!));
        }

        [Fact]
        public async Task PropagatesCancellationTokenToTokenProvider()
        {
            var provider = new RecordingTokenProvider();
            var inner = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));

            var sut = new AuthenticatedHttpClientHandler(provider) { InnerHandler = inner };
            var invoker = new HttpMessageInvoker(sut);

            using var cts = new CancellationTokenSource();
            _ = await invoker.SendAsync(
                new HttpRequestMessage(HttpMethod.Get, "https://test.local"),
                cts.Token);

            Assert.Equal(cts.Token, provider.LastCancellationToken);
        }

        private sealed class RecordingTokenProvider : ITokenProvider
        {
            public CancellationToken LastCancellationToken { get; private set; }

            public Task<TokenResponse> GetAccessTokenAsync(CancellationToken cancellationToken = default)
            {
                LastCancellationToken = cancellationToken;
                return Task.FromResult(new TokenResponse { AccessToken = "tok", ExpiresIn = 60 });
            }
        }
    }
}
