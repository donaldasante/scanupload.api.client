namespace ScanUpload.Api.Client.ApiClient
{
    /// <summary>
    /// Configuration options for the ScanUpload API client.
    /// Bind from configuration section <c>ScanUploadApiClient</c>.
    /// </summary>
    public sealed class ScanUploadApiClientOptions
    {
        /// <summary>
        /// Base URL of the ScanUpload API. No trailing slash required.
        /// Example: <c>https://hub.scanupload.net</c>.
        /// </summary>
        public string ScanUploadBaseUrl { get; set; } = string.Empty;

        /// <summary>
        /// HTTP timeout for download requests. Defaults to 2 minutes.
        /// </summary>
        public TimeSpan ScanUploadRequestTimeout { get; set; } = TimeSpan.FromMinutes(2);
    }
}
