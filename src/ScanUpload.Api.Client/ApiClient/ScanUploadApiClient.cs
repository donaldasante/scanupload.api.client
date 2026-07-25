using System.IO.Compression;

namespace ScanUpload.Api.Client.ApiClient
{
    /// <summary>
    /// Default <see cref="IScanUploadApiClient"/> implementation. Currently exposes
    /// only the file-management download endpoint.
    /// </summary>
    public sealed class ScanUploadApiClient : IScanUploadApiClient
    {
        private readonly HttpClient _httpClient;

        public ScanUploadApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        /// <inheritdoc />
        public async Task DownloadAsync(
            string sessionId,
            Func<string, Stream, CancellationToken, Task> processEntry,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                throw new ArgumentException("Session id is required.", nameof(sessionId));
            ArgumentNullException.ThrowIfNull(processEntry);

            var requestUri = new Uri(
                $"/api/file-management/download-session/{Uri.EscapeDataString(sessionId)}",
                UriKind.Relative);

            using var response = await _httpClient
                .GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();

            await using var responseStream = await response.Content
                .ReadAsStreamAsync(cancellationToken)
                .ConfigureAwait(false);

            using var zip = new ZipArchive(responseStream, ZipArchiveMode.Read, leaveOpen: false);

            foreach (var entry in zip.Entries)
            {
                await using var entryStream = entry.Open();
                await processEntry(entry.FullName, entryStream, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
