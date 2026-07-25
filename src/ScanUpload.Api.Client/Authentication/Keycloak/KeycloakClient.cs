using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ScanUpload.Api.Client.Authentication.Keycloak
{
    /// <summary>
    /// Default <see cref="IKeycloakClient"/> implementation that exchanges OAuth2
    /// <c>client_credentials</c> for a bearer token by calling the Keycloak
    /// OpenID-Connect token endpoint.
    /// </summary>
    public sealed class KeycloakClient : IKeycloakClient, IDisposable
    {
        private readonly HttpClient? _httpClient;
        private readonly KeycloakOptions _options;
        private readonly bool _ownsHttpClient;
        private bool _disposed;

        public KeycloakClient(
            IOptions<KeycloakOptions> options,
            HttpClient? httpClient = null
        )
        {
            ArgumentNullException.ThrowIfNull(options);
            _options = options.Value ?? throw new ArgumentNullException(nameof(options));
            ValidateConfiguration(_options);

            if (httpClient is null)
            {
                _httpClient = new HttpClient { Timeout = _options.KeycloakTimeout };
                _ownsHttpClient = true;
            }
            else
            {
                _httpClient = httpClient;
                _ownsHttpClient = false;
            }
        }

        public async Task<TokenResponse> GetClientCredentialsTokenAsync(
            CancellationToken cancellationToken = default
        )
        {
            var formData = new List<KeyValuePair<string, string>>
            {
                new("grant_type", "client_credentials"),
                new("client_id", _options.KeycloakClientId),
                new("client_secret", _options.KeycloakClientSecret),
            };

            if (!string.IsNullOrEmpty(_options.KeycloakScope))
            {
                formData.Add(new KeyValuePair<string, string>("scope", _options.KeycloakScope!));
            }

            using var content = new FormUrlEncodedContent(formData);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                _options.KeycloakTokenEndpoint
            )
            {
                Content = content,
            };

            try
            {
                using var response = await _httpClient!
                    .SendAsync(request, cancellationToken)
                    .ConfigureAwait(false);
                var responseContent = await response
                    .Content.ReadAsStringAsync(cancellationToken)
                    .ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    throw new KeycloakException(
                        "keycloak_request_failed",
                        $"Keycloak request failed with status {response.StatusCode}: {responseContent}",
                        (int)response.StatusCode
                    );
                }

                var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(
                    responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                );

                if (tokenResponse == null || string.IsNullOrEmpty(tokenResponse.AccessToken))
                {
                    throw new KeycloakException(
                        "invalid_response",
                        "Failed to deserialize token response"
                    );
                }

                if (!tokenResponse.IsSuccess)
                {
                    throw new KeycloakException(
                        tokenResponse.Error ?? "unknown_error",
                        tokenResponse.ErrorDescription ?? "Token request failed"
                    );
                }

                tokenResponse.ReceivedAtUtc = DateTime.UtcNow;
                return tokenResponse;
            }
            catch (HttpRequestException ex)
            {
                throw new KeycloakException(
                    "http_request_failed",
                    "HTTP request to Keycloak failed",
                    ex
                );
            }
            catch (TaskCanceledException ex)
            {
                throw new KeycloakException("request_timeout", "Request to Keycloak timed out", ex);
            }
            catch (JsonException ex)
            {
                throw new KeycloakException(
                    "invalid_json",
                    "Failed to parse Keycloak response",
                    ex
                );
            }
        }

        private static void ValidateConfiguration(KeycloakOptions options)
        {
            if (string.IsNullOrEmpty(options.KeycloakServerUrl))
                throw new InvalidOperationException("KeycloakServerUrl is required");

            if (string.IsNullOrEmpty(options.KeycloakRealm))
                throw new InvalidOperationException("KeycloakRealm is required");

            if (string.IsNullOrEmpty(options.KeycloakClientId))
                throw new InvalidOperationException("KeycloakClientId is required");

            if (string.IsNullOrEmpty(options.KeycloakClientSecret))
                throw new InvalidOperationException("KeycloakClientSecret is required");
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            if (_ownsHttpClient)
                _httpClient?.Dispose();

            _disposed = true;
        }
    }
}
