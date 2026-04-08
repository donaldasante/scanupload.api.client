using Microsoft.AspNetCore.Http;
using ScanUpload.Api.Client.Interface;
using ScanUpload.Api.Client.KeycloakIntegration;

namespace ScanUpload.Api.Client.UnitTest.TestDoubles
{
    internal sealed class DelegateHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler
    ) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? CapturedRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            if (request.Content != null)
            {
                CapturedRequestBody = await request.Content.ReadAsStringAsync();
            }
            return await handler(request, cancellationToken);
        }
    }

    internal sealed class FakeTokenProvider(TokenResponse tokenResponse) : ITokenProvider
    {
        public int Calls { get; private set; }

        public Task<TokenResponse> GetAccessTokenAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(tokenResponse);
        }
    }

    internal sealed class FakeKeycloakClient(Func<CancellationToken, Task<TokenResponse>> factory) : IKeycloakClient
    {
        public int Calls { get; private set; }

        public async Task<TokenResponse> GetClientCredentialsTokenAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            return await factory(cancellationToken);
        }
    }

    internal sealed class FakeProxyService : IScanUploadProxyService
    {
        public bool ShouldToken { get; set; }
        public bool ShouldApi { get; set; }

        public int TokenProxyCalls { get; private set; }
        public int ApiProxyCalls { get; private set; }

        public bool ShouldProxyToApi(HttpContext context) => ShouldApi;
        public bool ShouldProxyToTokenApi(HttpContext context) => ShouldToken;

        public Task ProxyRequestToApiAsync(HttpContext context)
        {
            ApiProxyCalls++;
            return Task.CompletedTask;
        }

        public Task ProxyRequestToTokenApiAsync(HttpContext context)
        {
            TokenProxyCalls++;
            return Task.CompletedTask;
        }
    }

    internal static class HttpContextFactory
    {
        public static DefaultHttpContext Create()
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();
            return context;
        }
    }
}
