namespace ScanUpload.Api.Client.Authentication.Keycloak
{
    /// <summary>
    /// Provides (and caches) OAuth2 bearer tokens for the ScanUpload API client.
    /// </summary>
    public interface ITokenProvider
    {
        /// <summary>
        /// Returns a usable bearer token, refreshing the cached token when needed.
        /// Safe to call concurrently.
        /// </summary>
        Task<TokenResponse> GetAccessTokenAsync(CancellationToken cancellationToken = default);
    }
}
