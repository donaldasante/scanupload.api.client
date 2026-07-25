using System.Text.Json.Serialization;

namespace ScanUpload.Api.Client.Authentication.Keycloak
{
    /// <summary>
    /// Standard OAuth2 / Keycloak token response payload.
    /// </summary>
    public sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonPropertyName("refresh_expires_in")]
        public int RefreshExpiresIn { get; set; }

        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; }

        [JsonPropertyName("token_type")]
        public string TokenType { get; set; } = "bearer";

        [JsonPropertyName("not-before-policy")]
        public int NotBeforePolicy { get; set; }

        [JsonPropertyName("session_state")]
        public string? SessionState { get; set; }

        [JsonPropertyName("scope")]
        public string? Scope { get; set; }

        [JsonPropertyName("error")]
        public string? Error { get; set; }

        [JsonPropertyName("error_description")]
        public string? ErrorDescription { get; set; }

        /// <summary>True when the response carries a usable access token.</summary>
        public bool IsSuccess => !string.IsNullOrEmpty(AccessToken) && string.IsNullOrEmpty(Error);

        /// <summary>UTC timestamp the token was received (used to compute expiry).</summary>
        public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Returns <c>true</c> when the token has expired, honouring an optional
        /// early-refresh safety margin.
        /// </summary>
        public bool IsExpired(int earlyRefreshSeconds = 0, DateTime? nowUtc = null)
        {
            var now = nowUtc ?? DateTime.UtcNow;
            var margin = Math.Max(0, earlyRefreshSeconds);
            return now >= ReceivedAtUtc.AddSeconds(Math.Max(0, ExpiresIn - margin));
        }
    }
}
