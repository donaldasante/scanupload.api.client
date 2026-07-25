using ScanUpload.Api.Client.Authentication.Keycloak;

namespace ScanUpload.Api.Client.UnitTest.TestDoubles
{
    /// <summary>
    /// Test double for <see cref="IKeycloakClient"/> that defers token generation to
    /// a user-supplied factory. Useful for exercising the cache logic in
    /// <see cref="TokenProvider"/>.
    /// </summary>
    internal sealed class FakeKeycloakClient(Func<CancellationToken, Task<TokenResponse>> factory) : IKeycloakClient
    {
        public int Calls { get; private set; }

        public async Task<TokenResponse> GetClientCredentialsTokenAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            return await factory(cancellationToken).ConfigureAwait(false);
        }
    }
}
