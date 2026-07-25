using ScanUpload.Api.Client.Authentication.Keycloak;
using System.Net.Http.Headers;

namespace ScanUpload.Api.Client.Authentication
{
    /// <summary>
    /// <see cref="DelegatingHandler"/> that attaches a cached bearer token
    /// (obtained from <see cref="ITokenProvider"/>) to every outgoing request.
    /// </summary>
    public sealed class AuthenticatedHttpClientHandler(ITokenProvider tokenProvider) : DelegatingHandler
    {
        private readonly ITokenProvider _tokenProvider = tokenProvider ?? throw new ArgumentNullException(nameof(tokenProvider));

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            ArgumentNullException.ThrowIfNull(request);

            var token = await _tokenProvider
                .GetAccessTokenAsync(cancellationToken)
                .ConfigureAwait(false);

            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
    }
}
