using ScanUpload.Api.Client.ApiClient;
using ScanUpload.Api.Client.UnitTest.TestDoubles;
using System.IO.Compression;
using System.Net;
using System.Text;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class ScanUploadApiClientTests
    {
        private static byte[] BuildZip(Action<ZipArchive> populate)
        {
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            {
                populate(zip);
            }
            return ms.ToArray();
        }

        [Fact]
        public async Task DownloadAsync_ProcessesEveryZipEntry()
        {
            var bytes = BuildZip(zip =>
            {
                var e1 = zip.CreateEntry("a.txt");
                using (var s = e1.Open())
                using (var w = new StreamWriter(s, Encoding.UTF8, leaveOpen: true))
                {
                    w.Write("A");
                }

                var e2 = zip.CreateEntry("b.txt");
                using (var s = e2.Open())
                using (var w = new StreamWriter(s, Encoding.UTF8, leaveOpen: true))
                {
                    w.Write("B");
                }
            });

            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(bytes),
                }));

            var sut = new ScanUploadApiClient(
                new HttpClient(handler) { BaseAddress = new Uri("https://api.local") });

            var names = new List<string>();
            var contents = new Dictionary<string, string>();

            await sut.DownloadAsync("session-1", async (name, stream, ct) =>
            {
                using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
                contents[name] = await reader.ReadToEndAsync(ct);
                names.Add(name);
            });

            Assert.Equal(2, names.Count);
            Assert.Contains("a.txt", names);
            Assert.Contains("b.txt", names);
            Assert.Equal("A", contents["a.txt"]);
            Assert.Equal("B", contents["b.txt"]);

            Assert.NotNull(handler.LastRequest);
            Assert.Equal(
                new Uri("https://api.local/api/file-management/download-session/session-1"),
                handler.LastRequest!.RequestUri);
        }

        [Fact]
        public async Task DownloadAsync_ThrowsOnNonSuccessStatus()
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
                {
                    Content = new StringContent("nope"),
                }));

            var sut = new ScanUploadApiClient(
                new HttpClient(handler) { BaseAddress = new Uri("https://api.local") });

            await Assert.ThrowsAsync<HttpRequestException>(
                () => sut.DownloadAsync("session-1", (_, _, _) => Task.CompletedTask));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public async Task DownloadAsync_ValidatesSessionId(string? sessionId)
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)));
            var sut = new ScanUploadApiClient(
                new HttpClient(handler) { BaseAddress = new Uri("https://api.local") });

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => sut.DownloadAsync(sessionId!, (_, _, _) => Task.CompletedTask));
        }

        [Fact]
        public async Task DownloadAsync_EscapesSessionIdInUri()
        {
            var handler = new DelegateHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(BuildZip(_ => { })),
                }));

            var sut = new ScanUploadApiClient(
                new HttpClient(handler) { BaseAddress = new Uri("https://api.local") });

            await sut.DownloadAsync("id/with/slashes", (_, _, _) => Task.CompletedTask);

            Assert.Equal(
                "https://api.local/api/file-management/download-session/id%2Fwith%2Fslashes",
                handler.LastRequest!.RequestUri!.ToString());
        }
    }
}
