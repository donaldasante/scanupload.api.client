namespace ScanUpload.Api.Client.ApiClient
{
    /// <summary>
    /// Strongly-typed client for the limited set of ScanUpload API endpoints
    /// exposed by this library (currently only file-download).
    /// </summary>
    public interface IScanUploadApiClient
    {
        /// <summary>
        /// Downloads the zipped file bundle for the given <paramref name="sessionId"/>
        /// and invokes <paramref name="processEntry"/> for every entry inside the archive.
        /// </summary>
        /// <param name="sessionId">The ScanUpload session identifier.</param>
        /// <param name="processEntry">
        /// Async callback invoked for each archive entry. Receives the entry name and a
        /// stream the caller must consume before returning.
        /// </param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task DownloadAsync(
            string sessionId,
            Func<string, Stream, CancellationToken, Task> processEntry,
            CancellationToken cancellationToken = default);
    }
}
