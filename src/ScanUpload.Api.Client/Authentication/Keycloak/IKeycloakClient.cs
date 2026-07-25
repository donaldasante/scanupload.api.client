namespace ScanUpload.Api.Client.Authentication.Keycloak
{
    /// <summary>
    /// Contract for an HTTP client that exchanges OAuth2 <c>client_credentials</c>
    /// for a bearer token from Keycloak.
    /// </summary>
    public interface IKeycloakClient
    {
        /// <summary>
        /// Requests a new bearer token using the configured client credentials.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The token response returned by Keycloak.</returns>
        /// <exception cref="KeycloakException">Thrown when the request or response is invalid.</exception>
        Task<TokenResponse> GetClientCredentialsTokenAsync(CancellationToken cancellationToken = default);
    }
}
