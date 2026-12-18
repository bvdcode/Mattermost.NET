# Server administration

[Back to Mattermost.NET](../README.md)

## Request an administrator upgrade notification

```csharp
await client.NotifyAdminAsync("professional", "mattermost.feature.guest_accounts",
    trialNotification: false, cancellationToken: cancellationToken);
```

Requires authentication. This records the current user's intent for later server-side administrator notification processing. It does not start a trial, buy a plan, install a license or confirm delivery of a notification. Pass native identifiers, not display labels. The server validates supported features and plans; built-in paid features use `professional` or `enterprise`. Plugin-specific feature requests can use an empty plan. Both strings are trimmed; the feature cannot be blank.

A repeated request for the same user and feature is rejected, even when the plan or trial flag changes. Cancellation cannot undo a saved intent, and native errors are propagated without retries. On Mattermost 12.0.0, live checks with a separate bot passed upgrade and trial intent creation, persistent duplicate rejection through SDK and independent HTTP, and unchanged user profile and server settings. Administrator notification delivery was not tested.

## Product notices

```csharp
IList<ProductNotice> notices = await client.GetProductNoticesAsync(teamId,
    ProductNoticeClientType.Web, "12.0.0", locale: "en", cancellationToken: cancellationToken);
if (notices.Count > 0)
{
    await client.MarkProductNoticesViewedAsync(notices.Select(notice => notice.Id), cancellationToken);
}
```

Requires authentication and Mattermost 5.26 or later. The client platform is web, desktop, iOS or Android. Pass the calling client's version, not necessarily the server's version. The server selects notices using settings, roles, versions, notice conditions and previous views; an empty list is valid. Reading does not mark notices viewed. The optional locale is sent to the server, which determines the returned language.

`ProductNotice` contains the selected message, optional button action and image, and administrator-audience flags. It is not the server's notice-source configuration. Markdown and `{{Mattermost}}` placeholders are preserved. Live checks on Mattermost 12.0.0 passed native JSON equality for all four platforms with and without a locale: a nonempty list for an ordinary bot and an empty list for an administrator. Server settings remained unchanged.

`MarkProductNoticesViewedAsync` requires a nonempty list and records views only for the current user, across teams. Identifiers are trimmed and copied before authentication; the server deduplicates them. Repeatable notices may return later according to server policy. Cancellation does not undo a recorded view. A live check with a separate bot passed actual disappearance of an eligible notice in SDK and direct readback, acceptance of duplicate identifiers, and preservation of another account's notices and server settings.

## Server health and timezones

```csharp
SystemStatusResponse health = await client.GetSystemStatusAsync(cancellationToken: cancellationToken);
SystemStatusResponse backends = await client.GetSystemStatusAsync(checkBackends: true, useRestSemantics: true, cancellationToken: cancellationToken);
IList<string> timezones = await client.GetSupportedTimezonesAsync(cancellationToken);
```

Use `Mattermost.Models.Responses` for `SystemStatusResponse`. Health checks do not authenticate, so they also work before login. The default check reads basic server health; `checkBackends: true` additionally asks the server to test database and file-storage connectivity, including test writes. Backend statuses are null when not requested.

By default, unhealthy health checks return HTTP 500 and throw `MattermostClientException`, retaining the response body. On Mattermost 9.6 or later, `useRestSemantics: true` returns the status as data; check `health.Status` rather than assuming HTTP success means the server is healthy. Supported timezone names require authentication. Both endpoints require Mattermost 3.10 or later.

## Log download and permission dependencies

```csharp
byte[] logFile = await client.DownloadServerLogsAsync(cancellationToken);
IList<string> permissions = await client.GetAncillaryPermissionsAsync(
    new[] { "sysconsole_read_user_management_users" }, cancellationToken);
```

Log download returns the current configured server log file, not a support archive or paged query. It requires `get_logs`; restricted administrators are rejected. The server must have an accessible log file. The response is buffered in memory and may contain sensitive server information.

Ancillary permission lookup requires Mattermost 9.10 or later and any authenticated account. It appends the server's permission dependencies to the requested system-console subsection permissions. It does not grant permissions, update roles or calculate the current user's effective access. Input names are trimmed and copied before authentication; unknown names and duplicate entries in the native response are preserved.

## Resolve a first redirect

```csharp
string location = await client.GetRedirectLocationAsync("http://example.com/path", cancellationToken);
```

Requires authentication. The Mattermost server makes a HEAD request without following redirects and returns its first `Location` header, including relative locations. An empty string means no location is available: link previews may be disabled, the target may be unreachable or blocked by server outbound-request restrictions, or no acceptable header was returned. Results are cached by the server. The SDK does not contact the target or resolve further redirects.

## Health Dashboard

```csharp
HealthFindingList findings = await client.GetHealthFindingsAsync(HealthFindingMuteFilter.All, cancellationToken);
```

Import `Mattermost.Models.Health` and `Mattermost.Enums`. Requires Mattermost 12.1 or later, the `HealthDashboard` flag, an Enterprise license, and `manage_system`. `MuteHealthFindingAsync` and `UnmuteHealthFindingAsync` take the finding's fingerprint. By default, the list excludes muted findings.

## SAML administration

```csharp
SamlCertificateStatus certificates = await client.GetSamlCertificateStatusAsync(cancellationToken);
int usersToUpdate = await client.ResetSamlAuthDataToEmailAsync(dryRun: true,
    userIds: new[] { userId }, cancellationToken: cancellationToken);
```

Import `Mattermost.Models.Saml`. `GetSamlMetadataAsync` returns the service provider's XML bytes without signing in. Certificate management and identity provider metadata lookup require the corresponding server permissions. Use `dryRun: true` to preview the number of accounts affected by an authentication data reset. Omitting `userIds` selects all eligible SAML users. An empty list is rejected.

## LDAP administration

```csharp
LdapGroupPage groups = await client.GetLdapGroupsAsync(query: "Engineering", isLinked: true,
    cancellationToken: cancellationToken);
await client.TestLdapConfigurationAsync(cancellationToken);
```

Import `Mattermost.Models.Ldap` for directory groups and diagnostic results. Group listing and linking require licensed LDAP group support and the corresponding permissions. Link and unlink methods take the group's LDAP primary key (`RemoteId`). To test proposed settings without saving them, pass the contents of the native `LdapSettings` configuration section to `TestLdapConnectionAsync` or `TestLdapDiagnosticsAsync`, without the enclosing section key.

## Custom brand image

`GetBrandImageAsync` downloads the server's brand image as PNG bytes without authentication. A missing image returns HTTP 404.

```csharp
byte[] image = await File.ReadAllBytesAsync("brand.png", cancellationToken);
await client.SetBrandImageAsync(image, "brand.png", cancellationToken);
byte[] storedImage = await client.GetBrandImageAsync(cancellationToken);
await client.DeleteBrandImageAsync(cancellationToken);
```

Uploading and deleting the server-wide brand image require `edit_brand`. Upload copies the bytes before authentication, uses the native multipart `image` field, and lets the server validate size, resolution and format. The server stores PNG and may back up a previous image. Neither operation enables custom branding or changes server configuration.

Deletion requires Mattermost 5.6 or later. A missing image returns HTTP 404; deletion does not restore a backup, remove backup files or disable custom branding. Canceling a request does not undo an upload or deletion already accepted by the server.

## Server busy flag

```csharp
await client.SetServerBusyAsync(seconds: 60, cancellationToken: cancellationToken);
ServerBusyState state = await client.GetServerBusyAsync(cancellationToken);
await client.ClearServerBusyAsync(cancellationToken);
```

`ServerBusyState` is in `Mattermost.Models.Responses`. Setting and clearing the busy flag require `manage_system` and Mattermost 5.20 or later. Busy mode temporarily disables non-critical server services such as search, presence and typing notifications; it does not restart the server. The duration is 1–86400 seconds, defaulting to 3600. Setting the flag replaces its current expiry; clearing removes the current flag even if another administrator set it. `ExpiresAt` is Unix seconds, not milliseconds.

The server expires the flag automatically. These methods do not poll, wait for expiry or perform automatic clearing; canceling a request does not undo a flag already accepted by the server. Callers should coordinate server-wide maintenance before replacing or clearing an existing flag.

## Server maintenance

```csharp
await client.ReloadServerConfigAsync(cancellationToken);
await client.InvalidateServerCachesAsync(cancellationToken);
await client.RecycleDatabaseConnectionsAsync(cancellationToken);
```

These are server-wide administrative operations, not client resets. They require `reload_config`, `invalidate_caches` and `recycle_database_connections`, respectively; restricted administrators are rejected. Reload reads the server's configuration storage and can apply externally changed settings. Cache invalidation can temporarily reduce performance while server caches are repopulated; it does not clear this client's authentication cache.

Database recycling replaces connections in the server's database pools without restarting the database or migrating data. The server can hold the request during its recycling window; in-use connections may remain until released. The SDK waits for the HTTP response without adding reconnect loops, retries or a separate completion wait. Canceling a request does not undo maintenance already accepted by the server.

## Permission schemes

```csharp
IList<Scheme> schemes = await client.GetSchemesAsync(scope: SchemeScope.Team,
    cancellationToken: cancellationToken);
Scheme scheme = await client.CreateSchemeAsync("Project permissions", SchemeScope.Team,
    name: "project_permissions", cancellationToken: cancellationToken);
await client.SetTeamSchemeAsync(teamId, scheme.Id, cancellationToken);
scheme = await client.PatchSchemeAsync(scheme.Id, description: "Project-specific roles",
    cancellationToken: cancellationToken);
IList<Team> teams = await client.GetSchemeTeamsAsync(scheme.Id, cancellationToken: cancellationToken);
await client.SetTeamSchemeAsync(teamId, "", cancellationToken);
await client.DeleteSchemeAsync(scheme.Id, cancellationToken);
```

The permission scheme API requires Mattermost 5.0+. List and individual reads require `sysconsole_read_user_management_permissions`; related-team and related-channel reads require their respective system-console read permissions. Creation, metadata changes and deletion require `sysconsole_write_user_management_permissions` and a license supporting custom schemes. The server creates role names and grants their initial permissions; use `UpdateRolePermissionsAsync` to update a scheme role's complete permission list.

`PatchSchemeAsync` sends only supplied name, display name and description. Null omits a field, an empty description clears it, and the server validates names. It does not change scope or role definitions. Team assignment accepts an empty scheme identifier to restore the system default. Channel assignment requires a nonempty channel-scoped scheme and `manage_system`; the native endpoint rejects an empty identifier. Both assignments change effective permissions and return completion status, not an updated resource. Use ordinary team/channel reads for subsequent inspection.

Request, response, paging, optional-field and cancellation tests cover all nine methods. Live checks on an unlicensed Mattermost 12.0.0 server passed empty administrator listing, native missing-scheme responses and permission/license rejection, matched against independent HTTP requests. Creation, successful metadata changes, deletion and assignment require a licensed instance and were not verified live.

## Terms of service

```csharp
TermsOfService terms = await client.GetTermsOfServiceAsync(cancellationToken);
await client.RegisterTermsOfServiceActionAsync(terms.Id, accepted: true,
    cancellationToken: cancellationToken);
UserTermsOfService acceptance = await client.GetUserTermsOfServiceAsync(cancellationToken);
```

Terms reads require authentication. Publishing with `CreateTermsOfServiceAsync(text)` requires `manage_system` and a license supporting custom terms; it does not enable enforcement or change server settings. Publishing identical text returns the existing version. Text is trimmed at its edges, with internal formatting preserved. Terms reads and publication require Mattermost 5.4+; reading an acceptance requires 5.6+.

Acceptance methods operate only on the authenticated account. Passing `accepted: false` removes its acceptance for that terms version; it does not delete the published terms. No published terms or no stored acceptance produces a native HTTP 404 error. The stored acceptance may refer to an older version; compare identifiers when current acceptance matters. Policy and audit behavior remain server-controlled. The native request uses `termsOfServiceId` and a boolean `accepted`.

Contract and cancellation tests cover all four methods. Live checks on an unlicensed Mattermost 12.0.0 server matched native missing-terms, missing-acceptance and publication license/permission errors for administrator and bot accounts. Publishing and successful acceptance/rejection were not verified live; configuration was unchanged.

## Client performance metrics

```csharp
long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
await client.SubmitPerformanceReportAsync(new PerformanceReport
{
    Start = now - 1000,
    End = now,
    Labels = new Dictionary<string, string> { ["platform"] = "windows", ["agent"] = "other" },
    Histograms = new List<MetricSample> { new MetricSample { Metric = "TTFB", Value = 125.5 } }
}, cancellationToken);
```

Requires authentication and Mattermost 9.9+. Reports default to schema version `0.1.0`. Labels are string maps, report times are Unix milliseconds and measurement units depend on the metric; timing measurements generally use milliseconds. Fractional values are preserved. Reports must have finite ordered timestamps and non-null samples with finite values. The SDK copies the complete report before authentication, and the server validates schema support, age and metric names. Unknown metric names are ignored.

The server returns HTTP 200 with an empty body when its metrics backend or client metrics are disabled. This method accepts that native success response without changing the shared JSON transport. HTTP success does not prove that samples were recorded. On the Mattermost 12.0.0 test server, administrator and bot submissions passed and matched direct HTTP 200 requests with empty bodies; its metrics backend was disabled, so recording was not verified. Server configuration was unchanged. Contract tests cover both native success response forms, nested input snapshots, validation, errors and cancellation.

## Enterprise upgrade reads

```csharp
await client.CheckEnterpriseUpgradeAllowedAsync(cancellationToken);
EnterpriseUpgradeStatus upgrade = await client.GetEnterpriseUpgradeStatusAsync(cancellationToken);
```

Both reads require `manage_system`. The eligibility check completes when the server allows an in-place upgrade; unsupported platforms and missing permissions remain native HTTP errors, not a `false` result. Status reading requires Mattermost 5.27+ and returns the native integer `Percentage` and nullable `Error`. An upgrade error can arrive inside HTTP 200, so inspect `Error`; zero progress with no error does not establish that an upgrade is running. Neither read starts an upgrade, downloads binaries or restarts the server.

## Server limits and usage

```csharp
ServerLimits limits = await client.GetServerLimitsAsync(cancellationToken);
```

`GetServerLimitsAsync` requires authentication. `ServerLimits` is in `Mattermost.Models.Responses`. User/guest limit and count fields require both system administrator status and `sysconsole_read_user_management_users`. Other users receive zeros for those fields, not proof that the server has no users or limits. Post-history fields remain available. `LastAccessiblePostTime` is a Unix-millisecond boundary, zero when no history limit is reached.

Mattermost 12.2 removed the three usage endpoints. Their SDK methods are obsolete but still callable on earlier servers:

- `GetPostsUsageAsync` (7.0+) returns a rounded count of non-deleted user posts, excluding system messages.
- `GetStorageUsageAsync` (7.1+) returns approximate storage in bytes.
- `GetTeamsUsageAsync` returns active teams and teams specifically archived by cloud limits, not every deleted team.

## Cloud diagnostics and billing

Most billing operations require a Mattermost Cloud workspace and the relevant billing permissions. A Cloud Preview license can also return a preview subscription. The CWS connectivity check does not require authentication.

Mattermost 12.2 removed the endpoints for `UpdateCloudCustomerAsync`, `UpdateCloudCustomerAddressAsync`, `GetCloudInvoicesAsync`, `DownloadCloudInvoicePdfAsync` and `CheckHostedCustomerSignupAsync`. These methods are obsolete and remain available for older servers. Reading the current customer and subscription is still supported.

```csharp
bool cwsAvailable = await client.CheckCwsConnectionAsync();
bool eligible = await client.ValidateCloudBusinessEmailAsync("admin@example.com");
```

Email validation requires an authenticated client and sends the address to CWS. On Mattermost 12.1.1, a rejected address can yield a malformed HTTP 200 body with two JSON objects instead of a single validation result; the SDK throws `JsonException` rather than returning `false` for that response. An HTTP error is reported as `MattermostClientException`.

## Server diagnostics

```csharp
var audits = await client.GetServerAuditsAsync(cancellationToken: cancellationToken);
var logs = await client.GetServerLogsAsync(logsPerPage: 100, cancellationToken: cancellationToken);
var metrics = await client.GetServerAnalyticsAsync(AnalyticsReport.Standard, cancellationToken: cancellationToken);
var busy = await client.GetServerBusyAsync(cancellationToken);
```

Audit reads require `read_audits`, log reads `get_logs` and a non-restricted administrator session, analytics `get_analytics`, and busy-state reads `manage_system`. Logs and audit entries may include private event details, addresses and session identifiers; handle them accordingly. Paging is zero-based; log pages contain 1–10,000 lines, selected with the native `logs_per_page` parameter.

Analytics requires Mattermost 4.0+. `AnalyticsReport` in `Mattermost.Enums` selects standard metrics, daily bot posts, daily posts, daily posting-user counts, or extra counters. An optional `teamId` filters by team. `AnalyticsRow` in `Mattermost.Models.Responses` preserves native metric/date labels and numeric values, including fractions. Live checks on Mattermost 12.0.0 passed all five global reports and four team-filtered reports; team-filtered `extra_counts` returned HTTP 500 while counting outgoing webhooks. That server error is propagated unchanged.

Busy-state reads require Mattermost 5.20+ and return `ServerBusyState` in `Mattermost.Models.Responses`. `ExpiresAt` is Unix seconds, not milliseconds, and may be negative while idle; `ExpiresTimestamp` preserves the server's readable timestamp. This method does not set or clear the busy flag.

## Test server connections and query structured logs

```csharp
await client.TestSiteUrlAsync("https://mattermost.example", cancellationToken);
await client.TestFileStoreConnectionAsync(cancellationToken);
string loggedMessage = await client.AddClientLogAsync("Integration error", error: true,
    cancellationToken: cancellationToken);
IDictionary<string, IList<JsonElement>> entries = await client.QueryServerLogsAsync(logsPerPage: 100,
    logLevels: new[] { "error" }, from: DateTimeOffset.UtcNow.AddHours(-1),
    cancellationToken: cancellationToken);
```

Site URL testing requires Mattermost 5.16+, `test_site_url` and a non-restricted administrator. It asks the server to ping the supplied absolute HTTP/HTTPS address without changing the configured URL. File-store testing requires Mattermost 11.10+ and `test_s3`; it tests the current local, S3 or Azure backend with temporary storage operations without saving configuration.

`AddClientLogAsync` submits DEBUG by default or ERROR with `error: true`. It preserves input whitespace and returns the server's prefixed message. The server may truncate long input and downgrade ordinary users' ERROR requests to DEBUG when developer mode is disabled. The active log sink and configured levels determine whether a message is stored; a successful response alone does not prove persistence. This method uses an authenticated session.

`QueryServerLogsAsync` requires `get_logs` and a non-restricted administrator. Results are grouped by native node name and retain each producer's JSON fields. Null or empty node/level lists impose no filter. Level strings are case-sensitive; JSON logs commonly use `"error"`, unlike the uppercase level requested when adding a client log. Dates retain their offsets and use the server's millisecond/offset layout; null bounds are unbounded. Paging is zero-based with 1–10,000 entries per node. Handle returned logs as sensitive data.

## Patch server configuration

```csharp
IDictionary<string, JsonElement> config = await client.PatchServerConfigAsync(
    new Dictionary<string, JsonElement>
    {
        ["TeamSettings"] = JsonSerializer.SerializeToElement(new { SiteName = "Support" })
    }, cancellationToken);
```

Requires Mattermost 5.20+ and a system console write permission. Supply native case-sensitive section names with JSON objects containing only the fields to change. The method copies input sections before authentication. Omitted configuration fields remain unchanged; environment overrides, server validation and security restrictions still apply. Plugin maps are not recursively field-patched. The returned configuration is permission-filtered and masks sensitive values. Cancellation cannot undo settings already applied.

## Replace server configuration

```csharp
IDictionary<string, JsonElement> config = await client.GetServerConfigAsync(cancellationToken: cancellationToken);
Dictionary<string, JsonElement> teamSettings = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
    config["TeamSettings"].GetRawText())!;
teamSettings["SiteName"] = JsonSerializer.SerializeToElement("Support");
config["TeamSettings"] = JsonSerializer.SerializeToElement(teamSettings);
IDictionary<string, JsonElement> updated = await client.UpdateServerConfigAsync(config, cancellationToken);
```

This is a full PUT, not a patch: omitted writable settings receive server defaults. Read the complete current configuration without `removeMasked` or `removeDefaults`, preserve its other fields, and use `PatchServerConfigAsync` for individual changes instead. Requires a system console write permission. Sections are copied before authentication; no configuration read or merge is performed by the SDK. Native masked secret placeholders retain existing secrets, while environment overrides, protected settings and validation remain enforced. Responses mask secrets and filter settings by permissions. A stale snapshot can overwrite concurrent edits; cancellation cannot undo settings already applied.

## Server configuration and release metadata

```csharp
IDictionary<string, JsonElement> config = await client.GetServerConfigAsync(cancellationToken: cancellationToken);
IDictionary<string, JsonElement> overrides = await client.GetEnvironmentConfigAsync(cancellationToken);
IList<AppliedSchemaMigration> migrations = await client.GetAppliedSchemaMigrationsAsync(cancellationToken);
bool setupComplete = await client.GetFirstAdminOnboardingCompleteAsync(cancellationToken);
ServerRelease release = await client.GetLatestServerReleaseAsync(cancellationToken);
```

Import `System.Text.Json` for configuration values and `Mattermost.Models.Responses` for migration/release models. Configuration retains native section and field names, including version-specific or plugin settings, and preserves JSON strings, booleans, numbers, arrays and objects. The server masks secrets and filters sections by system console read permissions; other configuration values may still be sensitive. Optional `removeMasked` and `removeDefaults` filters require Mattermost 10.4+.

`GetEnvironmentConfigAsync` requires Mattermost 4.10+ and returns permission-filtered flags indicating environment overrides, not environment variable values. A native `null` response becomes an empty dictionary. Migration reads require a system console read permission and return version/name pairs without running migrations. Initial-setup status requires `manage_system`; release metadata additionally requires a non-restricted administrator session. `ServerRelease` preserves all seven native fields, including release-note text and string timestamps. Reading release metadata does not upgrade the server.
