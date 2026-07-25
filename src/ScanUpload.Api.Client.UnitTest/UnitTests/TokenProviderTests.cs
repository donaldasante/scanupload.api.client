using Microsoft.Extensions.Options;
using ScanUpload.Api.Client.Authentication.Keycloak;
using ScanUpload.Api.Client.UnitTest.TestDoubles;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class TokenProviderTests
    {
        [Fact]
        public async Task GetAccessTokenAsync_UsesCache_WhenStillValid()
        {
            var token = new TokenResponse
            {
                AccessToken = "a",
                ExpiresIn = 3600,
                ReceivedAtUtc = DateTime.UtcNow,
            };
            var fake = new FakeKeycloakClient(_ => Task.FromResult(token));
            var options = Options.Create(new KeycloakOptions { KeycloakEarlyRefreshSeconds = 60 });

            using var sut = new TokenProvider(fake, options);

            var t1 = await sut.GetAccessTokenAsync();
            var t2 = await sut.GetAccessTokenAsync();

            Assert.Same(t1, t2);
            Assert.Equal(1, fake.Calls);
        }

        [Fact]
        public async Task GetAccessTokenAsync_Refreshes_WhenExpiredByMargin()
        {
            var call = 0;
            var fake = new FakeKeycloakClient(_ =>
            {
                call++;
                return Task.FromResult(new TokenResponse
                {
                    AccessToken = $"token-{call}",
                    ExpiresIn = 1,
                    ReceivedAtUtc = DateTime.UtcNow,
                });
            });

            var options = Options.Create(new KeycloakOptions { KeycloakEarlyRefreshSeconds = 120 });
            using var sut = new TokenProvider(fake, options);

            var first = await sut.GetAccessTokenAsync();
            var second = await sut.GetAccessTokenAsync();

            Assert.NotEqual(first.AccessToken, second.AccessToken);
            Assert.Equal(2, fake.Calls);
        }

        [Fact]
        public async Task GetAccessTokenAsync_RefreshesOnlyOnce_WhenCalledConcurrently()
        {
            var gate = new TaskCompletionSource<TokenResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
            var fake = new FakeKeycloakClient(async _ => await gate.Task);
            var options = Options.Create(new KeycloakOptions { KeycloakEarlyRefreshSeconds = 0 });
            using var sut = new TokenProvider(fake, options);

            var firstCall = sut.GetAccessTokenAsync();
            var secondCall = sut.GetAccessTokenAsync();

            gate.SetResult(new TokenResponse
            {
                AccessToken = "shared",
                ExpiresIn = 60,
                ReceivedAtUtc = DateTime.UtcNow,
            });

            var t1 = await firstCall;
            var t2 = await secondCall;

            Assert.Equal("shared", t1.AccessToken);
            Assert.Equal("shared", t2.AccessToken);
            Assert.Equal(1, fake.Calls);
        }

        [Fact]
        public async Task GetAccessTokenAsync_PropagatesCancellationToken()
        {
            var fake = new FakeKeycloakClient(ct =>
            {
                Assert.True(ct.IsCancellationRequested);
                ct.ThrowIfCancellationRequested();
                return Task.FromResult(new TokenResponse { AccessToken = "x" });
            });
            var options = Options.Create(new KeycloakOptions { KeycloakEarlyRefreshSeconds = 999 });

            using var sut = new TokenProvider(fake, options);
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => sut.GetAccessTokenAsync(cts.Token));
        }

        [Fact]
        public void Constructor_Throws_OnNullArguments()
        {
            var options = Options.Create(new KeycloakOptions());
            Assert.Throws<ArgumentNullException>(() => new TokenProvider(null!, options));

            var fake = new FakeKeycloakClient(_ => Task.FromResult(new TokenResponse()));
            Assert.Throws<ArgumentNullException>(
                () => new TokenProvider(fake, Options.Create<KeycloakOptions>(null!)!));
        }
    }
}
