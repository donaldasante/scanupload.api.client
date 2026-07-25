using ScanUpload.Api.Client.Authentication.Keycloak;

namespace ScanUpload.Api.Client.UnitTest.TestDoubles
{
    /// <summary>
    /// Deterministic <see cref="ITokenProvider"/> that returns a pre-canned token.
    /// </summary>
    internal sealed class FakeTokenProvider(TokenResponse tokenResponse) : ITokenProvider
    {
        public int Calls { get; private set; }

        public Task<TokenResponse> GetAccessTokenAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(tokenResponse);
        }
    }
}
