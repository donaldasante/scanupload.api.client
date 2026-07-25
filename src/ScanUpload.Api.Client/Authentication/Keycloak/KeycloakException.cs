namespace ScanUpload.Api.Client.Authentication.Keycloak
{
    /// <summary>
    /// Exception type raised by <see cref="KeycloakClient"/> and <see cref="TokenProvider"/>
    /// when an OAuth2 client_credentials request fails.
    /// </summary>
    public sealed class KeycloakException : Exception
    {
        /// <summary>Machine-readable error code (for example <c>keycloak_request_failed</c>).</summary>
        public string? ErrorCode { get; }

        /// <summary>HTTP status code returned by Keycloak, if applicable.</summary>
        public int? StatusCode { get; }

        public KeycloakException(string message)
            : base(message) { }

        public KeycloakException(string message, Exception innerException)
            : base(message, innerException) { }

        public KeycloakException(string errorCode, string message, Exception innerException)
            : base(message, innerException)
        {
            ErrorCode = errorCode;
        }

        public KeycloakException(string errorCode, string message, int statusCode)
            : base(message)
        {
            ErrorCode = errorCode;
            StatusCode = statusCode;
        }

        public KeycloakException(string errorCode, string message)
            : base(message)
        {
            ErrorCode = errorCode;
        }
    }
}
