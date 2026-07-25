namespace ScanUpload.Api.Client.Authentication.Keycloak
{
    /// <summary>
    /// Configuration options for the Keycloak client_credentials token flow used by
    /// the ScanUpload API client. Bind this from configuration section <c>Keycloak</c>.
    /// </summary>
    public sealed class KeycloakOptions
    {
        /// <summary>
        /// Base URL of the Keycloak server (no trailing slash).
        /// Example: <c>https://identity.scanupload.net/</c>.
        /// </summary>
        public string KeycloakServerUrl { get; set; } = string.Empty;

        /// <summary>
        /// Keycloak realm that hosts the ScanUpload client.
        /// Example: <c>scanupload-hub</c>.
        /// </summary>
        public string KeycloakRealm { get; set; } = string.Empty;

        /// <summary>
        /// OAuth2 client identifier.
        /// </summary>
        public string KeycloakClientId { get; set; } = string.Empty;

        /// <summary>
        /// OAuth2 client secret. Store securely (e.g. user secrets, Azure Key Vault).
        /// </summary>
        public string KeycloakClientSecret { get; set; } = string.Empty;

        /// <summary>
        /// Optional space-delimited OAuth2 scopes. Defaults to <c>scanupload.hub</c>.
        /// </summary>
        public string? KeycloakScope { get; set; } = "scanupload.hub";

        /// <summary>
        /// HTTP timeout for the token request. Defaults to 60 seconds.
        /// </summary>
        public TimeSpan KeycloakTimeout { get; set; } = TimeSpan.FromSeconds(60);

        /// <summary>
        /// Number of seconds before expiry that the cached token is considered stale
        /// and refreshed. Defaults to 120 seconds.
        /// </summary>
        public int KeycloakEarlyRefreshSeconds { get; set; } = 120;

        /// <summary>
        /// The fully qualified OpenID-Connect token endpoint URL.
        /// </summary>
        public string KeycloakTokenEndpoint =>
            $"{KeycloakServerUrl.TrimEnd('/')}/realms/{KeycloakRealm}/protocol/openid-connect/token";
    }
}
