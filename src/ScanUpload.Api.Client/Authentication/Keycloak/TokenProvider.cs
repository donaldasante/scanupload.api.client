using Microsoft.Extensions.Options;

namespace ScanUpload.Api.Client.Authentication.Keycloak
{
    /// <summary>
    /// In-process, thread-safe cache that returns bearer tokens obtained from
    /// <see cref="IKeycloakClient"/>. Refreshing is serialised via a semaphore
    /// to prevent token-endpoint stampedes.
    /// </summary>
    public sealed class TokenProvider : ITokenProvider, IDisposable
    {
        private readonly IKeycloakClient _keycloakClient;
        private readonly KeycloakOptions _options;
        private readonly SemaphoreSlim _refreshLock = new(1, 1);
        private TokenResponse? _cached;

        public TokenProvider(IKeycloakClient keycloakClient, IOptions<KeycloakOptions> options)
        {
            _keycloakClient = keycloakClient ?? throw new ArgumentNullException(nameof(keycloakClient));
            ArgumentNullException.ThrowIfNull(options);
            _options = options.Value ?? throw new ArgumentNullException(nameof(options));
        }

        public async Task<TokenResponse> GetAccessTokenAsync(CancellationToken cancellationToken = default)
        {
            // Fast path: cached token still valid
            var current = _cached;
            if (current != null && !current.IsExpired(_options.KeycloakEarlyRefreshSeconds))
                return current;

            // Slow path: serialised refresh
            await _refreshLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                current = _cached;
                if (current != null && !current.IsExpired(_options.KeycloakEarlyRefreshSeconds))
                    return current;

                _cached = await _keycloakClient
                    .GetClientCredentialsTokenAsync(cancellationToken)
                    .ConfigureAwait(false);
                return _cached;
            }
            finally
            {
                _refreshLock.Release();
            }
        }

        public void Dispose() => _refreshLock.Dispose();
    }
}
