namespace ScanUpload.Api.Client.UnitTest.TestDoubles
{
    /// <summary>
    /// Test-only <see cref="HttpMessageHandler"/> that delegates to a user-supplied
    /// function and captures the most recent request for assertions.
    /// </summary>
    internal sealed class DelegateHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler
    ) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? CapturedRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            if (request.Content is not null)
            {
                CapturedRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            }
            return await handler(request, cancellationToken).ConfigureAwait(false);
        }
    }
}
