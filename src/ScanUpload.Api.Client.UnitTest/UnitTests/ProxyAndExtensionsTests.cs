using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScanUpload.Api.Client.Extensions;
using ScanUpload.Api.Client.Interface;
using ScanUpload.Api.Client.KeycloakIntegration;
using ScanUpload.Api.Client.Middleware;
using ScanUpload.Api.Client.Proxy;
using ScanUpload.Api.Client.UnitTest.TestDoubles;
using System.Net;
using System.Text;
using System.Text.Json;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class ProxyAndExtensionsTests
    {
        private static ScanUploadProxyOptions CreateOptions() =>
            new()
            {
                ScanUploadTargetBaseUrl = "https://api.local",
                ScanUploadRoutePrefix = "/proxy",
                ScanUploadTokenRoute = "/proxy/token",
                ScanUploadStripRoutePrefix = true,
                ScanUploadHeadersToForward = ["X-Correlation-Id", "Content-Type"],
                ScanUploadAdditionalHeaders = new Dictionary<string, string> { ["X-From-Proxy"] = "true" },
                KeycloakServerUrl = "https://kc.local",
                KeycloakRealm = "realm-a",
                KeycloakClientId = "client-a",
                KeycloakClientSecret = "secret-a",
            };

        [Fact]
        public void ShouldProxyToApi_And_ShouldProxyToTokenApi_WorkAsExpected()
        {
            var handler = new DelegateHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
            var sut = new ScanUploadProxyService(
                new HttpClient(handler),
                Options.Create(CreateOptions()),
                new FakeTokenProvider(new TokenResponse { AccessToken = "x", ExpiresIn = 60 }),
                NullLogger<ScanUploadProxyService>.Instance
            );

            var apiContext = HttpContextFactory.Create();
            apiContext.Request.Path = "/proxy/files/1";

            var tokenContext = HttpContextFactory.Create();
            tokenContext.Request.Path = "/proxy/token";

            Assert.True(sut.ShouldProxyToApi(apiContext));
            Assert.True(sut.ShouldProxyToTokenApi(tokenContext));
        }

        [Fact]
        public async Task ProxyRequestToTokenApiAsync_WritesTokenPayload()
        {
            var handler = new DelegateHttpMessageHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
            var sut = new ScanUploadProxyService(
                new HttpClient(handler),
                Options.Create(CreateOptions()),
                new FakeTokenProvider(new TokenResponse { AccessToken = "abc", ExpiresIn = 123 }),
                NullLogger<ScanUploadProxyService>.Instance
            );

            var context = HttpContextFactory.Create();

            await sut.ProxyRequestToTokenApiAsync(context);

            context.Response.Body.Position = 0;
            var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
            using var doc = JsonDocument.Parse(json);
            Assert.Equal("abc", doc.RootElement.GetProperty("access_token").GetString());
            Assert.Equal(123, doc.RootElement.GetProperty("expires_in").GetInt32());
        }

        [Fact]
        public async Task ProxyRequestToApiAsync_ProxiesRequestAndResponse()
        {
            var downstream = new DelegateHttpMessageHandler(async (request, _) =>
            {
                var body = await request.Content!.ReadAsStringAsync();
                Assert.Equal("payload", body);
                Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
                Assert.Equal("access-1", request.Headers.Authorization?.Parameter);
                Assert.Equal("true", request.Headers.GetValues("X-From-Proxy").Single());
                Assert.Equal("123", request.Headers.GetValues("X-Correlation-Id").Single());
                Assert.Equal("https://api.local/files?a=1", request.RequestUri!.ToString());

                return new HttpResponseMessage(HttpStatusCode.Accepted)
                {
                    Content = new StringContent("ok", Encoding.UTF8, "text/plain"),
                };
            });

            var sut = new ScanUploadProxyService(
                new HttpClient(downstream),
                Options.Create(CreateOptions()),
                new FakeTokenProvider(new TokenResponse { AccessToken = "access-1", ExpiresIn = 60 }),
                NullLogger<ScanUploadProxyService>.Instance
            );

            var context = HttpContextFactory.Create();
            context.Request.Method = "POST";
            context.Request.Path = "/proxy/files";
            context.Request.QueryString = new QueryString("?a=1");
            context.Request.Headers["X-Correlation-Id"] = "123";
            context.Request.Headers.ContentType = "text/plain";
            var bodyBytes = Encoding.UTF8.GetBytes("payload");
            context.Request.Body = new MemoryStream(bodyBytes);
            context.Request.ContentLength = bodyBytes.Length;

            await sut.ProxyRequestToApiAsync(context);

            Assert.Equal(202, context.Response.StatusCode);
            context.Response.Body.Position = 0;
            var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
            Assert.Equal("ok", responseBody);
        }

        [Fact]
        public async Task ProxyRequestToApiAsync_Returns499_WhenRequestAborted()
        {
            var cts = new CancellationTokenSource();
            cts.Cancel();

            var downstream = new DelegateHttpMessageHandler((_, ct) => throw new TaskCanceledException("Request was canceled", null, ct));
            
            var sut = new ScanUploadProxyService(
                new HttpClient(downstream),
                Options.Create(CreateOptions()),
                new FakeTokenProvider(new TokenResponse { AccessToken = "x", ExpiresIn = 60 }),
                NullLogger<ScanUploadProxyService>.Instance
            );

            var context = HttpContextFactory.Create();
            context.Request.Path = "/proxy/a";
            context.Request.Method = "GET";
            context.RequestAborted = cts.Token;

            await sut.ProxyRequestToApiAsync(context);

            Assert.Equal(499, context.Response.StatusCode);
        }

        [Fact]
        public async Task ScanUploadProxyMiddleware_InvokesCorrectBranch()
        {
            var fake = new FakeProxyService { ShouldToken = true };
            var nextCalled = false;
            var middleware = new ScanUploadProxyMiddleware(_ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            }, fake);

            await middleware.InvokeAsync(HttpContextFactory.Create());

            Assert.Equal(1, fake.TokenProxyCalls);
            Assert.Equal(0, fake.ApiProxyCalls);
            Assert.False(nextCalled);
        }

        [Fact]
        public void AddScanUploadProxy_And_AddScanUploadApiClient_RegisterServices()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ScanUploadProxy:ScanUploadApiClient:ScanUploadBaseUrl"] = "https://download.local",
                    })
                .Build();

            var services = new ServiceCollection();
            services.AddLogging();

            services.AddScanUploadProxy(o =>
            {
                o.ScanUploadTargetBaseUrl = "https://api.local";
                o.ScanUploadRoutePrefix = "/proxy";
                o.KeycloakServerUrl = "https://kc.local";
                o.KeycloakRealm = "realm";
                o.KeycloakClientId = "id";
                o.KeycloakClientSecret = "secret";
            });

            services.AddScanUploadApiClient(config);

            using var provider = services.BuildServiceProvider();

            Assert.NotNull(provider.GetRequiredService<IScanUploadProxyService>());
            Assert.NotNull(provider.GetRequiredService<ITokenProvider>());
            Assert.NotNull(provider.GetRequiredService<IScanUploadApiClient>());
        }

        [Fact]
        public void UseScanUploadProxy_Extensions_ReturnBuilder()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddScanUploadProxy(o =>
            {
                o.ScanUploadTargetBaseUrl = "https://api.local";
                o.ScanUploadRoutePrefix = "/proxy";
                o.KeycloakServerUrl = "https://kc.local";
                o.KeycloakRealm = "realm";
                o.KeycloakClientId = "id";
                o.KeycloakClientSecret = "secret";
            });

            var app = new ApplicationBuilder(services.BuildServiceProvider());

            var a = app.UseScanUploadProxy();
            var b = app.UseScanUploadProxy("/proxy");

            Assert.NotNull(a);
            Assert.NotNull(b);
        }
    }
}
