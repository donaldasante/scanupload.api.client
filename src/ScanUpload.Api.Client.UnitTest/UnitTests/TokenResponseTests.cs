using ScanUpload.Api.Client.Authentication.Keycloak;
using Xunit;

namespace ScanUpload.Api.Client.UnitTest.UnitTests
{
    public sealed class TokenResponseTests
    {
        [Fact]
        public void IsSuccess_TrueOnlyWithTokenAndNoError()
        {
            Assert.True(new TokenResponse { AccessToken = "abc" }.IsSuccess);
            Assert.False(new TokenResponse { AccessToken = "abc", Error = "bad" }.IsSuccess);
            Assert.False(new TokenResponse().IsSuccess);
        }

        [Fact]
        public void IsExpired_HonoursEarlyRefreshMargin()
        {
            var token = new TokenResponse
            {
                AccessToken = "abc",
                ExpiresIn = 300,
                ReceivedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            };

            Assert.False(token.IsExpired(0, token.ReceivedAtUtc.AddSeconds(299)));
            Assert.True(token.IsExpired(0, token.ReceivedAtUtc.AddSeconds(300)));
            Assert.True(token.IsExpired(120, token.ReceivedAtUtc.AddSeconds(181)));
            Assert.False(token.IsExpired(120, token.ReceivedAtUtc.AddSeconds(179)));
        }

        [Fact]
        public void KeycloakException_Constructors_ExposeProperties()
        {
            var inner = new InvalidOperationException("x");

            var withCodeAndStatus = new KeycloakException("code-a", "message-a", 401);
            Assert.Equal("code-a", withCodeAndStatus.ErrorCode);
            Assert.Equal(401, withCodeAndStatus.StatusCode);

            var withInner = new KeycloakException("code-b", "message-b", inner);
            Assert.Equal("code-b", withInner.ErrorCode);
            Assert.Same(inner, withInner.InnerException);

            var withCodeOnly = new KeycloakException("code-c", "message-c");
            Assert.Equal("code-c", withCodeOnly.ErrorCode);
            Assert.Null(withCodeOnly.StatusCode);
        }
    }
}
