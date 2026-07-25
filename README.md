# ScanUpload.Api.Client — .NET Integration Guide

[ScanUpload](https://app.scanupload.net/) lets users scan and upload files from a mobile
device directly into your application via QR codes.

**ScanUpload.Api.Client** is a lightweight .NET client that:

1. Acquires an OAuth2 **client_credentials** bearer token from your Keycloak realm.
2. Downloads the zipped file bundle for a given ScanUpload session.

This allows easy integration into [ScanUpload](https://app.scanupload.net/) for downloading of files for a given session to your dot net backend.

The client targets **.NET 8** and **.NET 9**, making it compatible with:

-   ASP.NET Core 8 / 9 web applications
-   Worker services, console tools, and libraries
-   Containerised and cloud deployments

## Prerequisites

-   [.NET SDK 9.0+](https://dotnet.microsoft.com/en-us/download)
-   [A ScanUpload account](https://app.scanupload.net/)
-   A ScanUpload **Client ID** and **Client Secret** issued by Keycloak

## Install

```sh
dotnet add package ScanUpload.Api.Client
```

### Visual Studio

1.  Right‑click the project → **Manage NuGet Packages**
2.  Enable **Include prerelease**
3.  Search for **ScanUpload.Api.Client**
4.  Install the latest version

## Configuration

Add the configuration sections below to `appsettings.json`:

```json
{
  "ScanUploadApiClient": {
    "ScanUploadBaseUrl": "https://hub.scanupload.net",
    "ScanUploadRequestTimeout": "00:02:00"
  },
  "Keycloak": {
    "KeycloakServerUrl": "https://identity.scanupload.net/",
    "KeycloakRealm": "scanupload-hub",
    "KeycloakScope": "scanupload.hub"
  }
}
```

> 🔐 Never commit your client secret. Use **user secrets** locally and a secret store
> (Azure Key Vault, AWS Secrets Manager, etc.) in production.

### User secrets (local development)

```sh
dotnet user-secrets init
dotnet user-secrets set "Keycloak:KeycloakClientId"     "your-client-id"
dotnet user-secrets set "Keycloak:KeycloakClientSecret" "your-client-secret"
```

This produces a `secrets.json` such as:

```json
{
  "Keycloak": {
    "KeycloakClientId": "your-client-id",
    "KeycloakClientSecret": "your-client-secret"
  }
}
```

## Quick start

### 1. Register the client in `Program.cs`

```csharp
using ScanUpload.Api.Client.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScanUploadApiClient(builder.Configuration);

var app = builder.Build();

app.UseHttpsRedirection();
app.Run();
```

`AddScanUploadApiClient` does four things for you:

| Concern | What is registered |
|---|---|
| Token acquisition | `IKeycloakClient`, `ITokenProvider` (thread-safe cache) |
| HTTP transport | Typed `HttpClient` for `IScanUploadApiClient` |
| Authentication | `AuthenticatedHttpClientHandler` attaches a `Bearer` token to every request |
| Configuration binding | `KeycloakOptions` bound from the `Keycloak` section |

### 2. Download a session's files

```csharp
using ScanUpload.Api.Client.ApiClient;

app.MapGet("/download/{sessionId}", async (
    string sessionId,
    IScanUploadApiClient client,
    CancellationToken ct) =>
{
    var outputDir = Path.Combine(AppContext.BaseDirectory, "downloads", sessionId);
    Directory.CreateDirectory(outputDir);

    await client.DownloadAsync(sessionId, async (fileName, stream, token) =>
    {
        await using var fs = File.Create(Path.Combine(outputDir, fileName));
        await stream.CopyToAsync(fs, token);
    }, ct);

    return Results.Ok(new { savedTo = outputDir });
});
```

`DownloadAsync` streams the response and invokes your callback once per file inside the
zip. You decide where each entry goes — disk, blob storage, an in-memory pipeline, etc.

### 3. Programmatic configuration

If you prefer to bypass `IConfiguration` (for example in a console tool):

```csharp
builder.Services.AddScanUploadApiClient(
    configureOptions: o => o.ScanUploadBaseUrl = "https://hub.scanupload.net",
    configureKeycloak: o =>
    {
        o.KeycloakServerUrl    = "https://identity.scanupload.net/";
        o.KeycloakRealm         = "scanupload-hub";
        o.KeycloakClientId      = Environment.GetEnvironmentVariable("SU_CLIENT_ID")!;
        o.KeycloakClientSecret  = Environment.GetEnvironmentVariable("SU_CLIENT_SECRET")!;
        o.KeycloakScope         = "scanupload.hub";
    });
```

## Examples

### Console tool

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ScanUpload.Api.Client.ApiClient;
using ScanUpload.Api.Client.Extensions;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices(services =>
    {
        services.AddScanUploadApiClient(
            configureOptions: o => o.ScanUploadBaseUrl = "https://hub.scanupload.net",
            configureKeycloak: o =>
            {
                o.KeycloakServerUrl    = "https://identity.scanupload.net/";
                o.KeycloakRealm         = "scanupload-hub";
                o.KeycloakClientId      = Environment.GetEnvironmentVariable("SU_CLIENT_ID")!;
                o.KeycloakClientSecret  = Environment.GetEnvironmentVariable("SU_CLIENT_SECRET")!;
                o.KeycloakScope         = "scanupload.hub";
            });
    })
    .Build();

var client = host.Services.GetRequiredService<IScanUploadApiClient>();
var sessionId = args.Length > 0 ? args[0] : "demo-session";

await client.DownloadAsync(sessionId, async (name, stream, ct) =>
{
    await using var fs = File.Create(name);
    await stream.CopyToAsync(fs, ct);
});
```

### Get the bearer token only

```csharp
app.MapGet("/token", async (ITokenProvider provider, CancellationToken ct) =>
{
    var token = await provider.GetAccessTokenAsync(ct);
    return Results.Ok(new { token.AccessToken, token.ExpiresIn });
});
```

`ITokenProvider.GetAccessTokenAsync` returns a cached token and refreshes it only when
the cached token is within `KeycloakEarlyRefreshSeconds` (default `120`) of expiry.

## API surface

| Type | Purpose |
|---|---|
| `IScanUploadApiClient` | Public client contract. Currently exposes `DownloadAsync`. |
| `ScanUploadApiClient` | Default implementation backed by `HttpClient`. |
| `ScanUploadApiClientOptions` | `ScanUploadBaseUrl`, `ScanUploadRequestTimeout`. |
| `IKeycloakClient` | Exchanges `client_credentials` for an access token. |
| `KeycloakClient` | Default `IKeycloakClient` implementation. |
| `ITokenProvider` | Thread-safe, cached token provider. |
| `TokenProvider` | Default `ITokenProvider` implementation. |
| `TokenResponse` | Standard OAuth2 token payload. |
| `KeycloakException` | Typed exception with `ErrorCode` and `StatusCode`. |
| `KeycloakOptions` | Keycloak server URL, realm, client id/secret, scope, timeouts. |
| `AuthenticatedHttpClientHandler` | `DelegatingHandler` that attaches a `Bearer` token. |
| `ScanUploadApiClientExtensions.AddScanUploadApiClient` | One-call DI registration. |
| `KeycloakExtensions.AddScanUploadKeycloak` | Token pipeline only (no API client). |

## Compatibility notes

-   Targets `net8.0` and `net9.0`
-   Works with **ASP.NET Core**, worker services, and console hosts
-   Compatible with **Docker** and **Azure / AWS / on-prem** deployments
-   Safe for **LTS** environments
