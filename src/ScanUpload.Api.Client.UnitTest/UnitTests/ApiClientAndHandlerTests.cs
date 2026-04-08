using ScanUpload.Api.Client.ApiClient;
using ScanUpload.Api.Client.KeycloakIntegration;
using ScanUpload.Api.Client.Middleware;
using ScanUpload.Api.Client.UnitTest.TestDoubles;
using System.IO.Compression;
using System.Net;
using System.Text;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class ApiClientAndHandlerTests
    {
        [Fact]
        public async Task DownloadAsync_ProcessesEveryZipEntry()
        {
            var zipStream = new MemoryStream();
            using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
            {
                var e1 = zip.CreateEntry("a.txt");
                await using (var s = e1.Open())
                await using (var w = new StreamWriter(s, Encoding.UTF8, leaveOpen: true))
                {
                    await w.WriteAsync("A");
                }

                var e2 = zip.CreateEntry("b.txt");
                await using (var s = e2.Open())
                await using (var w = new StreamWriter(s, Encoding.UTF8, leaveOpen: true))
                {
                    await w.WriteAsync("B");
                }
            }

            zipStream.Position = 0;
            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StreamContent(zipStream),
                }));

            var sut = new ScanUploadApiClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.local") });
            var names = new List<string>();

            await sut.DownloadAsync("session-1", async (name, stream, ct) =>
            {
                using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
                _ = await reader.ReadToEndAsync(ct);
                names.Add(name);
            });

            Assert.Equal(2, names.Count);
            Assert.Contains("a.txt", names);
            Assert.Contains("b.txt", names);
        }

        [Fact]
        public async Task AuthenticatedHttpClientHandler_AddsBearerToken()
        {
            var provider = new FakeTokenProvider(new TokenResponse { AccessToken = "token-123" });
            var inner = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));

            var sut = new AuthenticatedHttpClientHandler(provider) { InnerHandler = inner };
            var invoker = new HttpMessageInvoker(sut);

            _ = await invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, "https://test.local"), CancellationToken.None);

            Assert.NotNull(inner.LastRequest);
            Assert.Equal("Bearer", inner.LastRequest!.Headers.Authorization?.Scheme);
            Assert.Equal("token-123", inner.LastRequest.Headers.Authorization?.Parameter);
        }
    }
}
