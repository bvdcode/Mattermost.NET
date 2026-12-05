# Integrations

[Back to Mattermost.NET](../README.md)

## Interactive message buttons and menus

Message actions support Mattermost buttons and select menus.

```csharp
using Mattermost.Models.Posts;
using System.Collections.Generic;

var props = new PostProps();
props.Attachments.Add(new PostPropsAttachment
{
    Text = "Choose an option",
    Actions =
    {
        new PostPropsSelectAction
        {
            Id = "actionoptions",
            Name = "Select an option...",
            DefaultOption = "opt2",
            Integration = new Integration
            {
                Url = "https://example.com/actionoptions",
                Context =
                {
                    ["action"] = "do_something"
                }
            },
            Options = new List<PostActionOption>
            {
                new PostActionOption("Option1", "opt1"),
                new PostActionOption("Option2", "opt2"),
                new PostActionOption("Option3", "opt3")
            }
        }
    }
});

await client.CreatePostAsync(channelId, "Message with a select menu", props: props);
```

For server-populated menus, set `DataSource` instead of `Options`:

```csharp
new PostPropsSelectAction
{
    Id = "actionusers",
    Name = "Select a user...",
    DataSource = PostActionDataSource.Users,
    Integration = new Integration
    {
        Url = "https://example.com/actionusers"
    }
};
```

When a user clicks a button or selects a menu option, Mattermost sends an HTTP `POST` request to the action's `Integration.Url`. Host that URL in your application and deserialize the JSON body with `PostActionIntegrationRequest`.

```csharp
app.MapPost("/mattermost/actions", (PostActionIntegrationRequest request) =>
{
    string action = request.Context["action"].GetString() ?? string.Empty;

    return Results.Ok(new
    {
        ephemeral_text = $"Received {action}"
    });
});
```

## Interactive dialogs

Interactive message actions and slash commands can open Mattermost interactive dialogs. Use the action payload's `trigger_id`, build an `InteractiveDialog`, and call `OpenInteractiveDialogAsync`.

```csharp
using Mattermost;
using Mattermost.Models.Dialogs;
using Mattermost.Models.Posts;
using System.Collections.Generic;

app.MapPost("/mattermost/actions", async (
    PostActionIntegrationRequest request,
    IMattermostClient mattermostClient) =>
{
    InteractiveDialog dialog = new InteractiveDialog
    {
        Title = "Create ticket",
        Elements = new List<InteractiveDialogElement>
        {
            new InteractiveDialogElement
            {
                DisplayName = "Summary",
                Name = "summary",
                Type = InteractiveDialogElementType.Text
            }
        }
    };

    await mattermostClient.OpenInteractiveDialogAsync(
        request.TriggerId,
        "https://example.com/mattermost/dialogs/submit",
        dialog);

    return Results.Ok();
});
```

The submit URL is your application endpoint. Deserialize the submitted payload with `InteractiveDialogSubmissionRequest` and return `InteractiveDialogResponse` when validation errors or multi-step form updates are needed.

```csharp
using Mattermost.Models.Dialogs;
using System.Collections.Generic;
using System.Text.Json;

app.MapPost("/mattermost/dialogs/submit", (InteractiveDialogSubmissionRequest request) =>
{
    JsonElement summaryElement;
    if (!request.Submission.TryGetValue("summary", out summaryElement)
        || string.IsNullOrWhiteSpace(summaryElement.GetString()))
    {
        return Results.Ok(new InteractiveDialogResponse
        {
            Errors = new Dictionary<string, string>
            {
                ["summary"] = "Summary is required."
            }
        });
    }

    return Results.Ok(new InteractiveDialogResponse
    {
        Type = "ok"
    });
});
```

For dynamic selects, set `InteractiveDialogElement.DataSource` to `InteractiveDialogDataSource.Dynamic`, set `DataSourceUrl`, and return `InteractiveDialogLookupResponse` from that lookup endpoint. For refresh or multi-step flows, set `InteractiveDialog.SourceUrl` and return `InteractiveDialogResponse` with `Type = "form"` and the replacement `Form`.

See Mattermost's [interactive dialogs documentation](https://developers.mattermost.com/integrate/plugins/interactive-dialogs/) for the full server-side flow and field behavior.

## OAuth applications

```csharp
using Mattermost.Models.OAuth;

OAuthServerMetadata metadata = await client.GetOAuthServerMetadataAsync();

OAuthApp application = await client.CreateOAuthAppAsync(new OAuthApp
{
    Name = "My integration",
    Description = "Account integration",
    Homepage = "https://example.com",
    CallbackUrls = new List<string> { "https://example.com/oauth/callback" }
});

OAuthApp information = await client.GetOAuthAppInfoAsync(application.Id);
IList<OAuthApp> authorized = await client.GetAuthorizedOAuthAppsAsync("me");

application.Description = "Updated integration description";
application = await client.UpdateOAuthAppAsync(application);
```

The OAuth service provider must be enabled. `GetOAuthServerMetadataAsync` reads the public discovery endpoint without authenticating or sending saved credentials. It returns issuer and endpoint URLs, supported scopes, grants and PKCE/authentication methods. `RegistrationEndpoint` is empty when dynamic registration is disabled. Confidential registration through `CreateOAuthAppAsync`, management reads, updates, deletion and secret regeneration require `manage_oauth`; managing another creator's application also requires `manage_system_wide_oauth`. Trust changes require `manage_system`. `CreateOAuthAppAsync` registers a confidential client with a server-generated secret; dynamic and public-client registration are not covered by this method.

`GetOAuthAppAsync`, `GetOAuthAppsAsync`, creation and regeneration responses can contain client secrets: store them securely and do not log them. `GetOAuthAppInfoAsync` needs only authentication and returns an empty secret. `GetAuthorizedOAuthAppsAsync` also omits secrets and requires `edit_other_users` when reading another account.

`UpdateOAuthAppAsync` replaces all editable settings, including callback URLs and the associated `MattermostAppId`; it is not a patch. Fetch the application first to retain values you are not changing. Creator, creation time, client secret and dynamic-registration state are preserved. Updates preserve custom-scheme callbacks and empty homepages of dynamic clients; the server applies the URL rules for the stored registration type. `RegenerateOAuthAppSecretAsync` returns the updated application; `DeleteOAuthAppAsync` removes the registration.

## OAuth Dynamic Client Registration

Use `RegisterOAuthClientAsync` for an OAuth client that registers itself. Unlike `CreateOAuthAppAsync`, this endpoint does not require a Mattermost user session. The server must enable both its OAuth provider and Dynamic Client Registration, and the callback must satisfy the server's redirect allowlist.

```csharp
using Mattermost;
using Mattermost.Models.OAuth;

using MattermostClient client = new MattermostClient("https://mm.example.com");
OAuthClientRegistration registration = await client.RegisterOAuthClientAsync(
    new[] { "https://myapp.example.com/oauth/callback" },
    clientName: "My integration",
    tokenEndpointAuthMethod: "none");

string clientId = registration.ClientId;
```

Use `none` for a public client, or `client_secret_post` for a confidential client. Never log a returned `ClientSecret`. If the provider metadata does not advertise a `RegistrationEndpoint`, dynamic registration is unavailable.

## Outgoing OAuth connections

```csharp
await client.UpdateOutgoingOAuthConnectionAsync(connectionId, new OutgoingOAuthConnectionSettings
{
    Name = "Reporting integration"
}, cancellationToken);
await client.ValidateOutgoingOAuthConnectionAsync(connectionId: connectionId, cancellationToken: cancellationToken);
```

Import `Mattermost.Models.OAuth`. These methods require an Enterprise license, enabled outgoing OAuth connections, and permission to manage them. The server does not return secrets or passwords. Leave credential fields unset to keep the stored values on update. Validation by ID uses the stored settings and contacts the OAuth provider.

## Custom slash commands

Register and manage custom commands through the API:

```csharp
var command = await client.CreateCommandAsync(new SlashCommand
{
    TeamId = teamId,
    Trigger = "hello",
    Method = "P",
    Url = "https://example.com/commands/hello",
    DisplayName = "Hello",
    AutoComplete = true,
    AutoCompleteDescription = "Say hello",
    AutoCompleteHint = "[name]"
}, cancellationToken);
var commands = await client.GetCommandsAsync(teamId, customOnly: true, cancellationToken: cancellationToken);
command.Description = "Hello command";
command = await client.UpdateCommandAsync(command, cancellationToken);
var autocomplete = await client.GetAutocompleteCommandsAsync(teamId, cancellationToken);
var suggestions = await client.GetCommandAutocompleteSuggestionsAsync(teamId, "/hello ", channelId, cancellationToken: cancellationToken);
```

`SlashCommand` and the autocomplete models are in `Mattermost.Models.SlashCommands`. Triggers do not include the leading slash. `Method` is `"P"` for POST or `"G"` for GET; command URLs must be absolute HTTP or HTTPS URLs. Commands must be enabled on the server. Management requires `manage_own_slash_commands` for the team and `manage_others_slash_commands` for another creator's commands. `CreatorId` can be specified on creation when those permissions allow it.

`UpdateCommandAsync` replaces writable settings; read a complete object with `GetCommandAsync` (Mattermost 5.22+) before changing it. The server preserves its token and creator; it does not persist plugin-provided structured autocomplete metadata for custom commands. `MoveCommandAsync` (Mattermost 5.22+) changes its team, `RegenerateCommandTokenAsync` returns a new secret and invalidates the old one, and `DeleteCommandAsync` removes the command. Treat command tokens as secrets. Listing with `customOnly: false` includes built-in/plugin commands and custom commands the current user can manage. Autocomplete listings may hide request URLs, methods, creators and tokens. Suggestions (Mattermost 5.24+) preserve input whitespace, include optional channel/thread context, and accept `"/"` for initial suggestions. Native autocomplete metadata and suggestion fields use PascalCase JSON names.

Execute a command as the current user:

```csharp
SlashCommandResponse response = await client.ExecuteCommandAsync(channelId, "/help",
    cancellationToken: cancellationToken);
```

Execution requires channel membership and `create_post` permission. Supply `teamId` for commands needing a team context in direct/group channels; ordinary channels determine their own team. `rootId` optionally places response posts in a thread. Arguments and their whitespace are sent unchanged. The server processes the response, so execution may create posts or invoke an external integration; do not post the returned text again automatically. Cancellation cannot undo an already executed command. `TriggerId` contains client trigger metadata when returned, and an empty server `response_type` is read as null. Existing integration responses still omit unset fields and serialize visibility as `"ephemeral"` or `"in_channel"`.

To implement the command's HTTP endpoint, use `SlashCommandRequestParser` to decode the URL-encoded POST body or GET query string and return a `SlashCommandResponse` as JSON.

For a POST command in an ASP.NET Core minimal API:

```csharp
using Mattermost.Helpers;
using Mattermost.Models.SlashCommands;
using System.IO;

app.MapPost("/mattermost/commands/weather", async (HttpRequest httpRequest) =>
{
    using StreamReader reader = new StreamReader(httpRequest.Body);
    string encodedParameters = await reader.ReadToEndAsync();
    SlashCommandRequest command = SlashCommandRequestParser.Parse(encodedParameters);

    // Validate the command token or Authorization header before processing the request.

    return Results.Json(new SlashCommandResponse
    {
        ResponseType = SlashCommandResponseType.InChannel,
        Text = $"Weather request: {command.Text}"
    });
});
```

For a GET command, pass the raw query string to the same parser:

```csharp
app.MapGet("/mattermost/commands/weather", (HttpRequest httpRequest) =>
{
    string encodedParameters = httpRequest.QueryString.Value ?? string.Empty;
    SlashCommandRequest command = SlashCommandRequestParser.Parse(encodedParameters);

    return Results.Json(new SlashCommandResponse
    {
        ResponseType = SlashCommandResponseType.Ephemeral,
        Text = $"Weather request: {command.Text}"
    });
});
```

`SlashCommandRequest.RootId` identifies the parent post when a command is invoked in a thread, while `UserMentions` and `ChannelMentions` map names in the command text to Mattermost identifiers. To return multiple immediate posts, add `SlashCommandResponseItem` values to `ExtraResponses`:

```csharp
return Results.Json(new SlashCommandResponse
{
    ResponseType = SlashCommandResponseType.InChannel,
    Text = "Weather report",
    ExtraResponses = new List<SlashCommandResponseItem>
    {
        new SlashCommandResponseItem
        {
            ResponseType = SlashCommandResponseType.Ephemeral,
            Text = "Only the command author can see this detail."
        }
    }
});
```

For work that completes after the initial request, send a `SlashCommandResponse` to the request's `ResponseUrl` using an application-managed `HttpClient`:

```csharp
await httpClient.PostAsJsonAsync(command.ResponseUrl, new SlashCommandResponse
{
    ResponseType = SlashCommandResponseType.InChannel,
    Text = "The delayed weather report is ready."
});
```

Validate the command token or authorization header before processing either request method. See Mattermost's [custom slash commands documentation](https://developers.mattermost.com/integrate/slash-commands/custom/) for command registration, request validation, and response behavior.

## Webhook management

```csharp
IncomingWebhook incoming = await client.CreateIncomingWebhookAsync(new IncomingWebhook
{
    ChannelId = channelId,
    DisplayName = "Build notifications",
    ChannelLocked = true
}, cancellationToken);

IList<IncomingWebhook> hooks = await client.GetIncomingWebhooksAsync(teamId,
    cancellationToken: cancellationToken);
incoming.Description = "Build status updates";
incoming = await client.UpdateIncomingWebhookAsync(incoming, cancellationToken);

OutgoingWebhook outgoing = await client.GetOutgoingWebhookAsync(outgoingWebhookId, cancellationToken);
outgoing.Description = "Updated description";
outgoing = await client.UpdateOutgoingWebhookAsync(outgoing, cancellationToken);
```

Webhook operations require the corresponding server setting and `manage_own_incoming_webhooks` or `manage_own_outgoing_webhooks` permission. Managing another owner's webhook requires the corresponding `manage_others_*` permission. Incoming hooks require access to their destination channel. Outgoing hooks target public channels; a team-wide hook has an empty `ChannelId` and requires trigger words. Callback URLs must be absolute HTTP(S) URLs. `OutgoingWebhookTriggerWhen` matches the first word exactly or by prefix. Username and icon overrides are subject to server settings, and incoming channel locking may be enforced by permissions.

Updates replace writable settings, so read the webhook first. For outgoing hooks, carry the existing `Token`: the server overwrites it, and the SDK rejects an empty token. `RegenerateOutgoingWebhookTokenAsync` returns the new configuration and token; update the receiver's token check accordingly. Creation ignores supplied IDs, tokens and timestamps; optional incoming `UserId` and outgoing `CreatorId` can assign another owner when permitted. Updates cannot change ownership or move a webhook to another team.

Incoming webhook identifiers grant access to their posting URLs; outgoing tokens authenticate callback payloads. Keep both secret. List methods return empty collections for JSON null or empty arrays. For outgoing lists, a channel filter takes precedence over a team filter. Deletion invalidates the webhook without deleting existing posts. HTTP errors are propagated.

## Mark the Plugin Marketplace visited

```csharp
await client.MarkMarketplaceVisitedByAdminAsync(cancellationToken);
bool visited = await client.GetMarketplaceVisitedByAdminAsync(cancellationToken);
```

Requires Mattermost 5.33+ and `manage_system`. Marking sets the server-wide first-administrator visit flag to true and broadcasts the change. It does not install plugins and cannot clear the flag. Repeated marking, independent native flag readback and non-administrator HTTP 403 passed live checks on Mattermost 12.0.0.

## Plugin metadata

```csharp
var installed = await client.GetPluginsAsync(cancellationToken);
var webapp = await client.GetWebappPluginsAsync(cancellationToken);
var statuses = await client.GetPluginStatusesAsync(cancellationToken);
var marketplace = await client.GetMarketplacePluginsAsync(filter: "calls", localOnly: true, cancellationToken: cancellationToken);
bool visited = await client.GetMarketplaceVisitedByAdminAsync(cancellationToken);
```

These methods only read metadata; they do not install, activate, disable or remove plugins. Installed manifests, active webapp manifests and runtime states require Mattermost 4.4+ and enabled plugins. Installed manifests and runtime states require `sysconsole_read_plugins`; webapp manifests omit server executables and setting definitions. Runtime states include cluster node identifiers, error details and server paths, which may be sensitive.

Models in `Mattermost.Models.Plugins` preserve manifest components, platform executable paths, setting definitions, grouped sections and selectable options. Plugin-defined property values and setting defaults use `JsonElement` to retain their native JSON types. Setting definitions are not current configured values. `PluginState` in `Mattermost.Enums` uses the native numeric values and retains unrecognized numeric states.

Marketplace reads require Mattermost 5.16+ with plugins and Marketplace enabled. `localOnly` excludes the remote catalog; `remoteOnly` excludes local and prepackaged metadata and may require remote Marketplace access to be enabled. They cannot both be true. Unless `remoteOnly` is true, `sysconsole_read_plugins` is required. The method returns the native matching list. Mattermost 12.0.0 ignores Marketplace pagination and `server_version` parameters, so this method does not expose them or apply client-side pagination. Reading the administrator visit flag requires Mattermost 5.33+ and `manage_system` and does not mark it visited.
