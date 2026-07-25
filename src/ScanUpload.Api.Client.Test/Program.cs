using ScanUpload.Api.Client.ApiClient;
using ScanUpload.Api.Client.Authentication.Keycloak;
using ScanUpload.Api.Client.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Bind both the ScanUploadApiClient section (for the download endpoint base URL)
// and the Keycloak section (for client_credentials token acquisition).
builder.Services.AddScanUploadApiClient(builder.Configuration);

builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Acquire a fresh token directly from Keycloak (does not touch the cache).
app.MapGet("/token", async (IKeycloakClient keycloakClient, CancellationToken ct) =>
{
    try
    {
        var token = await keycloakClient.GetClientCredentialsTokenAsync(ct);
        return Results.Ok(new { token.AccessToken, token.ExpiresIn });
    }
    catch (KeycloakException ex)
    {
        return Results.BadRequest(new { error = ex.ErrorCode, message = ex.Message });
    }
});

// Returns the cached bearer token (refreshes if needed).
app.MapGet("/cached-token", async (ITokenProvider provider, CancellationToken ct) =>
{
    try
    {
        var token = await provider.GetAccessTokenAsync(ct);
        return Results.Ok(new { token.AccessToken, token.ExpiresIn });
    }
    catch (KeycloakException ex)
    {
        return Results.BadRequest(new { error = ex.ErrorCode, message = ex.Message });
    }
});

// Downloads a session's zipped file bundle and writes each entry under ./output.
app.MapGet("/download-file/{sessionId}", async (
    string sessionId,
    IScanUploadApiClient client,
    CancellationToken ct) =>
{
    var outputDir = Path.Combine(Environment.CurrentDirectory, "output");
    Directory.CreateDirectory(outputDir);

    await client.DownloadAsync(sessionId, async (fileName, stream, cancellation) =>
    {
        Console.WriteLine($"Received file: {fileName}");
        await using var fs = File.Create(Path.Combine(outputDir, fileName));
        await stream.CopyToAsync(fs, cancellation);
    }, ct);

    return Results.Ok(new { savedTo = outputDir });
});

await app.RunAsync();
