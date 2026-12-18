# Client setup

[Back to Mattermost.NET](../README.md)

## Client interfaces

`IMattermostClient` combines the complete API and connection management. A service can instead depend on a narrower contract such as `IMattermostUsersClient`, `IMattermostPostsClient`, `IMattermostChannelsClient`, `IMattermostTeamsClient`, `IMattermostFilesClient`, `IMattermostIntegrationsClient`, `IMattermostEmojisClient`, `IMattermostGroupsClient`, or `IMattermostSystemClient`.

```csharp
using Mattermost;

using MattermostClient client = new MattermostClient(server, token);
IMattermostPostsClient posts = client;
await posts.CreatePostAsync(channelId, "Hello!");
```

All contracts share the same client instance and authentication state. The owning application disposes the `MattermostClient`; no separate client instances are needed for API groups. Some operations use a [separate HTTP transport](#using-a-custom-httpclient) to prevent redirects and cookies.

## Authentication



### Use a personal access token or bot token

```csharp
using Mattermost;

const string server = "https://mm.your-server.com";
const string token = "your-personal-access-token-or-bot-token";

using var client = new MattermostClient(server, token);

var me = await client.GetMeAsync();
Console.WriteLine($"Authenticated as @{me.Username}");
```

When a token is provided through the constructor, Mattermost.NET validates and caches the current user on the first authorized API call.

### Use username and password

```csharp
using Mattermost;

const string server = "https://mm.your-server.com";

using var client = new MattermostClient(server);

var me = await client.LoginAsync("username-or-email", "password");
Console.WriteLine($"Authenticated as @{me.Username}");
```

You cannot use `LoginAsync` on a client that was constructed with an API token.

Before signing in again with a password or an external provider, await `client.StopReceivingAsync()`. Login throws `InvalidOperationException` while the WebSocket receiver is active. Wait for sign-in to finish before starting another login or calling `StartReceivingAsync()`; overlapping attempts throw `InvalidOperationException`.

## Receiving real-time events

Call `StartReceivingAsync` to connect to the Mattermost WebSocket API and receive events.

```csharp
using Mattermost;

const string server = "https://mm.your-server.com";
const string token = "your-personal-access-token-or-bot-token";

using var client = new MattermostClient(server, token);

client.OnConnected += (_, e) =>
{
    Console.WriteLine($"Connected to {e.Uri}");
};

client.OnDisconnected += (_, e) =>
{
    Console.WriteLine($"Disconnected: {e.CloseStatusDescription}");
};

client.OnLogMessage += (_, e) =>
{
    Console.WriteLine(e.Message);
};

client.OnMessageReceived += (_, e) =>
{
    string text = e.Message.Post.Text ?? string.Empty;

    if (string.Equals(text, "ping", StringComparison.OrdinalIgnoreCase))
    {
        _ = e.Client.CreatePostAsync(e.Message.Post.ChannelId, "pong");
    }
};

await client.StartReceivingAsync();

Console.WriteLine("Bot is running. Press Enter to stop.");
Console.ReadLine();

await client.StopReceivingAsync();
```

`OnMessageReceived` handles new posts only. For edits and deletions, subscribe to `client.OnEventReceived` and check `e.Event` for `MattermostEvent.PostEdited` or `MattermostEvent.PostDeleted`. This handler also receives your own events, regardless of message filters.

`e.EventName` preserves the server's original event name (for example, `post_edited`) even when `e.Event` is `MattermostEvent.Unknown`. `e.RawUpdateJson` contains the event's `data` object.

The client automatically reconnects when the WebSocket connection is lost. You only need `StartReceivingAsync` when you want to receive WebSocket events; regular REST API calls work without it.

Calling `StartReceivingAsync()` again closes the current connection before starting a new one. If you stop receiving, log out of that session, or request another restart while the connection is closing, the pending start is canceled with `OperationCanceledException`.

Once authenticated, `StopReceivingAsync()` stops dispatching new events and gives the server up to two seconds to complete the WebSocket close handshake. If the handshake times out, `OnDisconnected` reports a null close status. When stopping from an event handler, avoid synchronously waiting on the stop task: the receiver needs the handler to return.

### Typing notifications

Notify a channel or thread that the authenticated user or bot is typing:

```csharp
await client.SendTypingAsync(channelId, cancellationToken: cancellationToken);
await client.SendTypingAsync(channelId, parentId: rootPostId, cancellationToken: cancellationToken);
```

This uses Mattermost's [REST typing endpoint](https://api.mattermost.com/#tag/users/operation/PublishUserTyping), available in server version 5.26 and later. It works without `StartReceivingAsync` or a WebSocket connection. Omit `parentId` for a channel notification, or supply the thread's root post ID.

Each call publishes one notification; repeat calls while typing continues. Completion means the server accepted the request, not that a recipient displayed the indicator. Server errors use the usual `MattermostClientException`, and cancellation also covers automatic token authentication.

## Incoming message filtering

By default, `OnMessageReceived` ignores messages authored by the currently authorized user. This prevents common bot loops where a bot reacts to its own posts.

```csharp
client.Options.IgnoreOwnMessages = true; // default
```

To receive the bot's own messages too, disable this option:

```csharp
client.Options.IgnoreOwnMessages = false;
```

`MessageEventArgs.IsCurrentUser` tells whether the received message was authored by the currently authorized user.

```csharp
client.OnMessageReceived += (_, e) =>
{
    if (e.IsCurrentUser)
    {
        Console.WriteLine("Received my own message.");
    }
};
```

You can also provide a custom incoming message filter. Return `true` to dispatch `OnMessageReceived`; return `false` to suppress the event.

```csharp
client.Options.IncomingMessageFilter = e =>
{
    string text = e.Message.Post.Text ?? string.Empty;
    return text.StartsWith("!", StringComparison.Ordinal);
};
```

The custom filter runs after the built-in own-message filter. If you want the custom filter to evaluate own messages, set `IgnoreOwnMessages` to `false`.

```csharp
client.Options.IgnoreOwnMessages = false;
client.Options.IncomingMessageFilter = e => !e.IsCurrentUser;
```

## Using a custom HttpClient

You can pass your own `HttpClient` when you need custom transport behavior, such as a proxy, timeout, custom handler, logging handler, or `IHttpClientFactory` integration.

```csharp
using Mattermost;
using System.Net;
using System.Net.Http;

const string server = "https://mm.your-server.com";
const string token = "your-personal-access-token-or-bot-token";

var handler = new HttpClientHandler
{
    UseCookies = false,
    Proxy = new WebProxy("http://corp-proxy:8080")
};

using var httpClient = new HttpClient(handler)
{
    Timeout = TimeSpan.FromSeconds(20)
};

using var client = new MattermostClient(server, token, httpClient);

var me = await client.GetMeAsync();
Console.WriteLine($"Authenticated as @{me.Username}");
```

When an external `HttpClient` is provided, Mattermost.NET uses it only as transport and does not dispose it. The Mattermost server URL still comes from `server` / `serverUri`; `HttpClient.BaseAddress` is not used as the Mattermost server identity.

To intercept both buffered requests and streamed downloads, use a `DelegatingHandler`. `GetFileStreamAsync` uses `ResponseHeadersRead`, which bypasses overrides of `HttpClient.SendAsync(HttpRequestMessage, CancellationToken)`.

Mattermost.NET sends authentication per request and does not mutate `HttpClient.DefaultRequestHeaders.Authorization`. Any default headers configured by the caller remain owned by the caller.

The built-in transport disables cookies and uses Bearer tokens for both API-token authentication and username/password sessions. For an external `HttpClient`, set `HttpClientHandler.UseCookies = false` unless you deliberately manage cookie authentication and CSRF yourself. Mattermost gives an authentication cookie priority over a Bearer header, so a stored cookie can cause write requests to fail or authenticate as a different session. The library does not change a supplied handler's settings or cookie container.

Available constructors:

```csharp
new MattermostClient();
new MattermostClient(string serverUrl);
new MattermostClient(Uri serverUri);
new MattermostClient(string serverUrl, string apiKey);
new MattermostClient(Uri serverUri, string apiKey);
new MattermostClient(string serverUrl, HttpClient httpClient);
new MattermostClient(Uri serverUri, HttpClient httpClient);
new MattermostClient(string serverUrl, string apiKey, HttpClient httpClient);
new MattermostClient(Uri serverUri, string apiKey, HttpClient httpClient);
new MattermostClient(Uri serverUri, HttpClient httpClient, Action<HttpClientHandler> configureRestrictedHttpHandler);
new MattermostClient(Uri serverUri, string apiKey, HttpClient httpClient, Action<HttpClientHandler> configureRestrictedHttpHandler);
```

CWS sign-in, CWS webhooks, manual server tests, and remote cluster peer requests do not follow redirects or use cookies. When supplying an external `HttpClient`, configure a dedicated handler for these calls; they fail before sending if it is not configured. For example, use the same proxy as your ordinary client:

```csharp
using var client = new MattermostClient(new Uri(server), token, httpClient,
    restricted => restricted.Proxy = new WebProxy("http://corp-proxy:8080"));
```

Mattermost.NET owns this separate handler, copies the ordinary client's timeout at construction, and does not copy its default request headers. Clients using the built-in transport do not need additional configuration.

## Client settings

```csharp
IDictionary<string, string> config = await client.GetClientConfigAsync(
    authenticated: true, cancellationToken: cancellationToken);
IDictionary<string, string> license = await client.GetClientLicenseAsync(
    cancellationToken: cancellationToken);
long load = await client.GetLicenseLoadMetricAsync(cancellationToken);
```

Client configuration and license methods return the server's string-valued maps; boolean and numeric values remain strings, and available keys vary with server version, settings and permissions. Both methods default to an anonymous request without sending the saved token. Set `authenticated: true` to use the current account. Additional license information requires `read_license_information` permission. These methods neither change server configuration nor activate a license.

The license load metric requires authentication and Mattermost 10.8 or later. It is the monthly active non-bot, non-deleted user count divided by the licensed user limit, multiplied by 1000 and rounded; 1000 represents 100 percent. It is zero when no license or user limit is present. HTTP errors are propagated.
