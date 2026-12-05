# Users and accounts

[Back to Mattermost.NET](../README.md)

## Get current user

```csharp
var me = await client.GetMeAsync();
Console.WriteLine(me.Username);
```

## Bot accounts

```csharp
var bots = await client.GetBotsAsync(cancellationToken: cancellationToken);
var bot = await client.CreateBotAsync("notification-bot", "Notifications", cancellationToken: cancellationToken);
var details = await client.GetBotAsync(bot.UserId, cancellationToken: cancellationToken);
await client.PatchBotAsync(bot.UserId, description: "Channel notifications", cancellationToken: cancellationToken);
await client.DisableBotAsync(bot.UserId, cancellationToken);
await client.EnableBotAsync(bot.UserId, cancellationToken);
await client.AssignBotAsync(bot.UserId, ownerUserId, cancellationToken);
```

These methods require Mattermost 5.10+. `Bot` is in `Mattermost.Models.Bots`; its `UserId` identifies the associated user account, and its `OwnerId` may identify a user or plugin. Bot creation must be enabled and requires `create_bot`; bots cannot create other bots. The current user becomes the owner. Creation does not issue an API token.

Reading owned bots requires `read_bots`; reading others' bots also requires `read_others_bots`. Lists use zero-based pages and positive page sizes. `includeDeleted: true` includes disabled bots in list/single reads. `onlyOrphaned: true` filters to bots whose owner was deactivated. An inaccessible or missing bot may produce HTTP 404.

`PatchBotAsync` changes only supplied fields: null leaves a field unchanged, while an empty display name or description clears it. At least one field is required; usernames cannot be blank. Management methods require permission to manage the bot. Disabling preserves the account but prevents its credentials from authenticating; protected system bots may reject this operation. Assignment changes ownership to a non-bot user.

On Mattermost 5.26 or later, administrators with `manage_system` can convert accounts in either direction:

```csharp
Bot convertedBot = await client.ConvertUserToBotAsync(userId, cancellationToken);
User account = await client.ConvertBotToUserAsync(convertedBot.UserId, newPassword,
    email: "account@example.com", cancellationToken: cancellationToken);
```

Both methods retain the account identifier. User-to-bot conversion makes the account its own bot owner, clears external authentication credentials and revokes its sessions. Bot-to-user conversion sets the supplied password and removes bot metadata. Null `email` preserves the existing address. `setSystemAdmin: true` requests administrator privileges; the default does not demote an existing administrator. Use `PatchUserAsync` for other profile fields.

## Personal access tokens

```csharp
var createdToken = await client.CreateUserAccessTokenAsync(userId, "Notification service", cancellationToken);
var metadata = await client.GetUserAccessTokenAsync(createdToken.Id, cancellationToken);
var userTokens = await client.GetUserAccessTokensAsync(userId, cancellationToken: cancellationToken);
var allTokens = await client.GetAllUserAccessTokensAsync(cancellationToken: cancellationToken);
var matches = await client.SearchUserAccessTokensAsync(username, cancellationToken);
await client.DisableUserAccessTokenAsync(createdToken.Id, cancellationToken);
await client.EnableUserAccessTokenAsync(createdToken.Id, cancellationToken);
long policyViolations = await client.GetNonCompliantUserAccessTokenCountAsync(cancellationToken);
```

`UserAccessToken` is in `Mattermost.Models.Users`. `Id` is the metadata identifier used by management methods, not the authentication secret. Only creation returns `Token`; save that value securely without logging it. Metadata reads and searches omit it. `ExpiresAt` is Unix milliseconds, with zero indicating no expiry; an enabled token may still be expired.

Creation and user-specific reads require Mattermost 4.1+, token enable/disable 4.4+, server-wide lists and search 4.7+, and the policy count 11.1+. Lists use zero-based pages and positive page sizes. Creation requires `create_user_access_token`, metadata reads `read_user_access_token`, and disabling `revoke_user_access_token`, along with permission to edit the owning user or bot. Global lists, search and policy counts require `manage_system`. Personal tokens must be enabled for non-bot accounts. Creation requests no expiry; server lifetime policies may reject that request. OAuth sessions may not create or change token activation.

Run activation changes using another credential: disabling a token invalidates its sessions and prevents that token from re-enabling itself. Re-enabling restores activation but does not extend the expiry time. The policy count is read-only and returns zero when no maximum token lifetime is configured.

## Find users

```csharp
var byId = await client.GetUserAsync(userId);
var byUsername = await client.GetUserByUsernameAsync("username");
var byEmail = await client.GetUserByEmailAsync("user@example.com");
```

For bulk profile lookup, send IDs or usernames in one request:

```csharp
var users = await client.GetUsersByIdsAsync(userIds, cancellationToken: cancellationToken);
var namedUsers = await client.GetUsersByUsernamesAsync(new[] { "alice", "@bob" }, cancellationToken);
```

Collections must be nonempty and contain no blank entries. Results may omit missing or inaccessible users and do not preserve the input order; match profiles by `User.Id`. The optional `since` parameter of `GetUsersByIdsAsync` filters profiles updated after a Unix timestamp in milliseconds (requires Mattermost 5.14 or later). Zero disables filtering.

For suggestions, channel memberships and account activity:

```csharp
var knownIds = await client.GetKnownUserIdsAsync(cancellationToken);
var suggestions = await client.AutocompleteUsersAsync("alice", teamId, channelId, cancellationToken: cancellationToken);
long totalUsers = await client.GetTotalUserCountAsync(cancellationToken);
var groupMembers = await client.GetUsersByGroupChannelIdsAsync(groupChannelIds, cancellationToken);
var memberships = await client.GetUserChannelMembersAsync("me", page: 0, perPage: 60, cancellationToken: cancellationToken);
var sessions = await client.GetUserSessionsAsync("me", cancellationToken);
var audits = await client.GetUserAuditsAsync("me", page: 0, perPage: 60, cancellationToken: cancellationToken);
```

Known IDs are users sharing any channel with the current account, including direct and group channels (Mattermost 5.23+). Autocomplete does not search email addresses; an empty search string requests initial suggestions. A channel filter requires its team ID. `UserAutocomplete.Users` contains in-channel matches and `OutOfChannel` contains matches outside that channel; without a channel filter, `Users` is the main result list. Optional suggestion lists may be absent.

The user count is subject to server visibility restrictions. Group-channel lookup (Mattermost 5.14+) accepts 1–50 IDs, returns other members keyed by channel ID, excludes the current user, and omits channels the current user does not belong to. Membership listing (Mattermost 6.2+) always requests a JSON-array page, with team metadata on each `ChannelMemberWithTeamData`; increase `page` to retrieve more. Session and audit methods return metadata, not usable authentication tokens. Reading another user's memberships, sessions or audits requires `edit_other_users` permission.

## Current session device properties

```csharp
await client.UpdateSessionDeviceAsync(deviceId: "android_rn:your-push-token",
    notificationDisabled: true, mobileVersion: "2.12.0",
    cancellationToken: cancellationToken);

// Change only the notification setting; retain device IDs and mobile version.
await client.UpdateSessionDeviceAsync(notificationDisabled: false,
    cancellationToken: cancellationToken);
```

Updates the authenticated session, not the user profile or every session. At least one property must be supplied. Null omits a property and preserves its stored value; it does not clear it. Supplied strings cannot be blank and are sent unchanged. Device IDs include native platform prefixes; `voipDeviceId` accepts an Apple VoIP token on servers supporting that field. The server validates formats and strict semantic versions.

Attaching a device extends the session's mobile expiry and revokes the same user's other sessions with the same device ID. Use real device identifiers deliberately; push delivery also depends on server configuration. Notification and version properties are sent as native string values under `device_notification_disabled` and `mobile_version`.

## Count users with administrator filters

```csharp
long members = await client.GetFilteredUserCountAsync(teamId: teamId, includeBots: true,
    cancellationToken: cancellationToken);
long administrators = await client.GetFilteredUserCountAsync(roles: new[] { "system_admin" },
    cancellationToken: cancellationToken);
```

Requires Mattermost 5.26 or later and `sysconsole_read_user_management_users`. Counts are 64-bit. Deactivated accounts, bots and remote users are excluded by default; the server must support remote accounts for that option to have an effect. Team and channel IDs restrict membership. Optional role collections must be nonempty; names are trimmed, deduplicated and sent as native comma-separated filters.

The server combines supplied system, team and channel role filters with OR. Team and channel role filters require their respective IDs and exclude system administrators. For example, `team_user` selects ordinary team users rather than team administrators or guests.

## Read user presence

```csharp
var presence = await client.GetUserStatusAsync("me", cancellationToken);
var statuses = await client.GetUsersStatusesByIdsAsync(userIds, cancellationToken);
Console.WriteLine(presence.Status);
```

These methods return `UserPresence` with a typed `UserStatus` (`Online`, `Offline`, `Away`, `DoNotDisturb`, or `OutOfOffice`), `IsManual`, `LastActivityAt` (Unix milliseconds), and `DoNotDisturbEndTime` (Unix seconds; zero means no expiry). Bulk status lookup requires actual user IDs, not `"me"`; match responses by `UserId`, not list position. Server errors are propagated, including a missing single-user status.

## Update user presence and custom status

```csharp
using Mattermost.Models.Enums;

UserPresence presence = await client.UpdateUserStatusAsync("me", UserStatus.Away,
    cancellationToken: cancellationToken);
long dndExpiry = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
await client.UpdateUserStatusAsync("me", UserStatus.DoNotDisturb, dndExpiry, cancellationToken);

DateTimeOffset expiry = DateTimeOffset.UtcNow.AddHours(1);
await client.UpdateUserCustomStatusAsync("me", "coffee", "Taking a break",
    CustomStatusDuration.OneHour, expiry, cancellationToken);
await client.ClearUserCustomStatusAsync("me", cancellationToken);
await client.DeleteRecentUserCustomStatusAsync("me", "coffee", "Taking a break",
    CustomStatusDuration.OneHour, expiry, cancellationToken);
```

Presence updates accept `Online`, `Offline`, `Away` and `DoNotDisturb`; `OutOfOffice` is readable but cannot be set through this endpoint. Setting `Online` resumes automatic activity-based presence. DND expiry is in Unix seconds; zero means no expiry.

Custom statuses require the server feature to be enabled. Omitting `duration` and `expiresAt` creates a non-expiring status. Every other `CustomStatusDuration` requires an explicit future `expiresAt`; the duration is a label, not a calculation of the deadline. Updating another user requires `edit_other_users` permission. HTTP errors are propagated.

Clearing the current custom status preserves its recent history. History deletion uses the POST endpoint and must match the stored emoji, text, duration and expiry exactly. Strings are preserved without trimming; use the stored text if the server truncated it to its 100-character limit. Removing a recent entry does not clear the current status.

## Mark all direct messages or a team read

```csharp
ChannelViewResponse direct = await client.MarkAllDirectMessagesReadAsync("me", cancellationToken);
ChannelViewResponse team = await client.MarkAllTeamChannelsReadAsync("me", teamId, cancellationToken);
```

Requires Mattermost 11.3 or later and the server's `EnableShiftEscapeToMarkAllRead` feature flag. When disabled, the native endpoint returns HTTP 501; the SDK does not enable the flag or fall back to a different operation. The direct-message method includes group messages. The team method applies to the specified team's channels. Both also mark followed threads in their scope read and may clear push notifications.

The response uses the existing `ChannelViewResponse`: status and channel IDs mapped to Unix-millisecond view times. Updating another user requires `edit_other_users`; the team operation also requires `view_team` for the requesting account. Cancellation cannot undo read-state changes already accepted.

## Manage user multi-factor authentication

```csharp
using Mattermost.Models.Users;

MfaSecret setup = await client.GenerateMfaSecretAsync("me", cancellationToken);
byte[] qrPng = Convert.FromBase64String(setup.QRCode);
await client.UpdateUserMfaAsync("me", true, authenticatorCode, cancellationToken);
await client.UpdateUserMfaAsync("me", false, cancellationToken: cancellationToken);
```

MFA generation and activation require the server's `EnableMultifactorAuthentication` setting. These methods do not change server settings. Use the current user or an account you have permission to edit; OAuth sessions cannot call these endpoints. Activation supports email/password and LDAP accounts, and the server may impose additional MFA requirements when editing another user.

Generation immediately replaces the account's stored secret, even if MFA is already active, but does not activate MFA. `Secret` is base32 and `QRCode` is a base64 PNG containing the authenticator setup URI. Treat both as credentials; display the QR securely and do not log either value. Obtain `authenticatorCode` from the configured authenticator. Activation requires a nonempty code, preserved exactly, and consumes it; use a fresh code for the next login. Deactivation ignores the code and clears the stored secret. The server sends an MFA-change email. Cancellation cannot undo an accepted secret or state change, and native errors are propagated without retries.

## Test notification delivery

```csharp
await client.SendTestNotificationAsync(cancellationToken);
```

Requires authentication. Mattermost creates a direct channel with its system bot if needed and posts a notification test message to the current user. The request has no body and does not change notification settings. Cancellation cannot undo a message already created. Successful completion confirms the server operation, not email or push delivery to a device.

On Mattermost 12.0.0, a live check with a separate bot passed creation of exactly one direct message from `system-bot`, independent native post readback, and unchanged user notification preferences and server settings. Email and push delivery were not tested.

## User preferences

```csharp
IList<Preference> preferences = await client.GetPreferencesAsync("me", cancellationToken);
IList<Preference> category = await client.GetPreferencesByCategoryAsync("me", "display_settings", cancellationToken);
Preference preference = await client.GetPreferenceAsync("me", "display_settings", "use_military_time", cancellationToken);
preference.Value = "true";
await client.UpdatePreferencesAsync("me", new[] { preference }, cancellationToken);
await client.DeletePreferencesAsync("me", new[] { preference }, cancellationToken);
```

`Preference` is in `Mattermost.Models.Users`. Updating or deleting preferences accepts 1–100 objects with the target user's actual `UserId`, even when the route uses `"me"`. Updates change only the supplied preference keys. Names and values are preserved, including empty names and whitespace in values; use category lookup for preferences with empty names. Deletion identifies preferences by user, category, and name and ignores their values. Reading another user's preferences or changing them requires `edit_other_users`. Missing category and single-preference errors are propagated.

## Read roles

```csharp
Role role = await client.GetRoleByNameAsync("channel_user", cancellationToken);
Role byId = await client.GetRoleAsync(role.Id, cancellationToken);
IList<Role> selectedRoles = await client.GetRolesByNamesAsync(new[] { "system_user", "channel_user" }, cancellationToken);
IList<Role> allRoles = await client.GetRolesAsync(cancellationToken);
```

Use `Mattermost.Models.Roles` for `Role`. It contains permission identifiers, built-in and scheme-management flags, an optional scheme ID, and 64-bit Unix-millisecond timestamps. Single and bulk lookups require authentication and Mattermost 4.9 or later. Reading all roles requires `manage_system` and Mattermost 5.33 or later. Bulk lookup accepts up to 100 distinct names; whitespace and duplicates are removed. Match responses by `Id` or `Name`, not input position. HTTP errors are propagated.

## Read custom emojis

```csharp
using Mattermost.Models.Emojis;

IList<Emoji> emojis = await client.GetEmojisAsync(page: 0, perPage: 100,
    sortByName: true, cancellationToken: cancellationToken);
Emoji emoji = await client.GetEmojiAsync(emojiId, cancellationToken);
Emoji namedEmoji = await client.GetEmojiByNameAsync(":party_parrot:", cancellationToken);
byte[] image = await client.GetEmojiImageAsync(namedEmoji.Id, cancellationToken);
IList<Emoji> selected = await client.GetEmojisByNamesAsync(new[] { "party_parrot", "custom_rocket" }, cancellationToken);
IList<Emoji> matches = await client.SearchEmojisAsync("parrot", prefixOnly: false, cancellationToken: cancellationToken);
IList<Emoji> suggestions = await client.AutocompleteEmojisAsync("party_", cancellationToken);
```

The lookup methods return metadata for custom emojis, not the built-in emoji catalog. `GetEmojiImageAsync` returns the original image bytes without decoding or converting them. All these methods require authentication and custom emojis enabled on the server. `Emoji` contains `Id`, `Name`, `CreatorId`, and 64-bit creation, update, and deletion timestamps in Unix milliseconds.

Pages are zero-based with 1–200 entries; the default page size is 60. Name sorting, lookup by name, search, and autocomplete require Mattermost 4.7 or later. Bulk name lookup requires Mattermost 9.2 or later and accepts up to 200 distinct names. Duplicate names are removed; missing and built-in names are omitted from the response. Match results by `Name` or `Id`, not input position.

Names and search terms have surrounding whitespace and colons removed; case is preserved. Search matches anywhere in the name unless `prefixOnly: true` is set and returns up to 200 results. Autocomplete always matches a prefix and returns up to 100 results. Both are sorted by name. A missing single emoji produces an API error; a search without matches returns an empty list. HTTP errors, including disabled custom emojis or unsupported endpoints, are propagated.

## User account management

```csharp
var user = await client.CreateUserAsync(username, email, password, cancellationToken);
await client.PatchUserAsync(user.Id, new UserPatch { Nickname = "" }, cancellationToken);
await client.UpdateUserPasswordAsync(user.Id, newPassword, currentPassword, cancellationToken);
await client.UpdateUserActiveAsync(user.Id, active: true, cancellationToken: cancellationToken);
```

`CreateUserAsync` creates an email/password account using the current authenticated session. Signup restrictions apply unless the session is a system administrator. Invitation signup and external authentication are not supported by this method. Passwords are sent unchanged and must meet server policy.

`UserPatch` in `Mattermost.Models.Users` omits null fields. Empty strings clear optional name/nickname/position fields; username, email and locale cannot be blank. A supplied `Props`, `NotifyProps` or `Timezone` replaces that whole native map, not individual entries. Preserve existing values when changing only one map entry. `Password` confirms an own-email change; it does not update the password. Other-user profile edits require `edit_other_users`; provider-managed or locked fields may be rejected.

## Replace a complete user profile

```csharp
User updated = await client.UpdateUserAsync(userId, new UserProfileUpdate
{
    Username = "account",
    Email = "account@example.com",
    Locale = "en",
    Nickname = "New nickname",
    AllowMarketing = false
}, cancellationToken);
```

This uses `PUT /users/{user_id}` and requires an actual user ID, not `me`. Unlike `UserPatch`, `UserProfileUpdate` replaces all editable profile fields: unspecified optional text is cleared, null or empty profile properties clear the map, and null or empty notification properties reset native defaults. Null timezone clears its map. `AllowMarketing` is always written, including `false`. Supply the complete maps and values you intend to keep; use `PatchUserAsync` for individual changes.

The input is copied before authentication. The SDK does not fetch, merge or retry the profile automatically. Roles, activity, authentication credentials, account timestamps and the password itself are not replaced. `Password` is only the current-password confirmation for changing your own email. The native server enforces permissions, provider-managed fields, profile locks and email verification. The existing `User` response model does not expose every native property or notification key; do not use it as a complete replacement snapshot.

`DeactivateUserAsync` archives the account and revokes sessions without permanent deletion. `UpdateUserActiveAsync` can reactivate it; administrative user-management permission is required except for permitted self-deactivation. `UpdateUserRolesAsync` replaces system roles and requires `manage_roles`. Own-password changes require the current password; authorized administrators may omit it for other accounts. Administrative changes may send email notifications.

`ResetUserFailedAttemptsAsync` resets email/password or LDAP lockout counters and requires `sysconsole_write_user_management_users`. `VerifyUserEmailAsync` marks email verified without sending a verification message and requires `manage_system`. `RevokeUserSessionAsync` takes the session ID, not its token; `RevokeAllUserSessionsAsync` revokes every session of one account and requires Mattermost 4.4+. Both require ownership or `edit_other_users`. Session revocation does not delete personal access tokens, which can create new sessions while valid.

## Rotate or revoke access tokens

```csharp
DateTimeOffset expiry = DateTimeOffset.UtcNow.AddDays(30);
UserAccessToken replacement = await client.RotateUserAccessTokenAsync(tokenId,
    expiresAt: expiry.ToUnixTimeMilliseconds(), cancellationToken: cancellationToken);
await client.RevokeUserAccessTokenAsync(otherTokenId, cancellationToken);
```

Pass the token's ID, not its authentication secret. Rotation requires Mattermost 10.10+ and returns a new secret while preserving the ID, owner and description. Store the returned secret securely; the old secret and its sessions are immediately invalidated. `expiresAt` is the new Unix-millisecond expiry; its default zero removes expiry, subject to server lifetime policy. Disabled tokens cannot be rotated. Rotation requires `create_user_access_token`, permission to edit the owner and, for an administrator's token, `manage_system`.

Revocation requires Mattermost 4.1+, `revoke_user_access_token` and permission to edit the owner. It permanently removes the token and its sessions; unlike `DisableUserAccessTokenAsync`, it cannot be reversed. Neither operation permits OAuth sessions. Cancellation cannot undo an operation already completed on the server; use a separate administrative credential when rotating or revoking the token currently in use.

## Administrative user reports

`GetUsersWithInvalidEmailsAsync(page: 0, perPage: 60, cancellationToken: cancellationToken)` reads the server's separate invalid-email report. It requires `sysconsole_read_user_management_users` and `EnableOpenServer=false`. The server selects eligible active password accounts using its domain restrictions and role rules, excluding bots and deactivated accounts. This is not email syntax or mailbox validation: without domain restrictions, valid addresses can appear. The SDK preserves that server selection. Live checks passed a nonempty native-equal result, known active/inactive/bot exclusions, paging, an empty final page and ordinary-bot permission rejection. A restricted-domain configuration was not tested.

```csharp
IList<UserReport> users = await client.GetUserReportsAsync(
    pageSize: 50,
    hideInactive: true,
    dateRange: UserReportDateRange.Last30Days,
    cancellationToken: cancellationToken);
long total = await client.GetUserReportCountAsync(
    hideInactive: true,
    cancellationToken: cancellationToken);

if (users.Count > 0)
{
    UserReport last = users[users.Count - 1];
    IList<UserReport> next = await client.GetUserReportsAsync(
        pageSize: 50,
        fromId: last.Id,
        fromColumnValue: last.Username,
        hideInactive: true,
        dateRange: UserReportDateRange.Last30Days,
        cancellationToken: cancellationToken);
}
```

Both reads require `sysconsole_read_user_management_users`. Reports exclude bots and include active and deactivated accounts by default. `UserReport` is in `Mattermost.Models.Users`; report enums are in `Mattermost.Enums`. `ChannelCount` counts memberships in active public/private channels. `Teams` is the server-formatted list of team display names, not IDs. Timestamps use Unix milliseconds; nullable statistics distinguish missing values from zero.

Pagination uses a user ID and the exact value of the selected sort column, not page numbers. Keep filters, sorting and the statistics period unchanged between requests. `previousPage: true` reads before the cursor. Page sizes range from 1 through 100. The server ignores cursors with an empty column value; the SDK rejects them. Username ordering avoids that limitation because usernames are nonempty.

`dateRange` limits post statistics, not account selection or the total count. `hasNoTeam` overrides `teamId`; a non-null `guestFilter` overrides `role` and includes only guests. `AllGuests` means all guest accounts, not all users. `hideActive` selects deactivated users, while `hideInactive` selects active users; they cannot both be true.

## Manage user authentication metadata

```csharp
User user = await client.GetUserByAuthDataAsync(externalId, cancellationToken);
UserAuthentication authentication = await client.UpdateUserAuthenticationAsync(
    user.Id, "saml", externalId, cancellationToken);
await client.UpdateUserAuthenticationAsync(user.Id, "email", cancellationToken: cancellationToken);
```

Import `Mattermost.Models.Users`. Both methods require a system administrator. Lookup uses the exact external authentication identifier, without an authentication-provider filter; it is not a username or email search. Supply the representation stored by that provider. Case and whitespace are preserved, and the native identifier limit is 128 UTF-8 bytes, not 128 characters. Lookup also obeys native user-visibility rules and returns an API error when no match exists.

Authentication updates require Mattermost 4.6 or later. Use the native provider name; the server validates supported providers. For `email`, pass null authentication data; other providers require a nonempty identifier. The response contains only authentication metadata, not a user profile. The native email response may omit both fields, represented as an empty `AuthService` and null `AuthData`.

Updating authentication revokes the user's sessions and is not atomic: authentication metadata may already have changed if revocation fails. It neither configures an identity provider nor verifies an external login. Returning to email does not set a password; use `UpdateUserPasswordAsync` separately when required. Other profile fields are not updated. Cancellation cannot undo an accepted change.

## Check direct-message eligibility

```csharp
bool allowed = await client.CanUserDirectMessageAsync(userId, otherUserId, cancellationToken);
```

Requires Mattermost 10.11 or later and authentication. The server checks whether the source user can see the target and, when shared-channel synchronization is available, whether the necessary connection to a remote user's original cluster exists. This does not create a DM, send a post or verify that both supplied IDs exist. Local-user results are available without enabling remote-cluster synchronization.

## Role permissions and account emails

```csharp
Role role = await client.GetRoleByNameAsync("channel_user", cancellationToken);
await client.UpdateRolePermissionsAsync(role.Id, permissions, cancellationToken);

await client.InviteUsersToTeamAsync(teamId, new[] { "member@example.org" }, cancellationToken);
await client.SendPasswordResetEmailAsync("member@example.org", cancellationToken);
await client.SendVerificationEmailAsync("member@example.org", redirect: "/team-name",
    cancellationToken: cancellationToken);
```

`UpdateRolePermissionsAsync` replaces the complete list, so preserve permissions you want to retain. An empty list removes all permissions. The input is copied before authentication; duplicates are handled by the native server. Unprotected roles require `sysconsole_write_user_management_permissions`; protected system roles require `manage_system` instead. A second check additionally requires `sysconsole_write_user_management_permissions` for the server's standard member/admin roles, or `sysconsole_write_user_management_system_roles` for other roles, including custom roles. For example, editing `system_admin` requires both `manage_system` and `sysconsole_write_user_management_system_roles`. License checks and restrictions on protected permissions remain native HTTP errors.

`InviteUsersToTeamAsync` requires `invite_user` and `add_user_to_team`. It uses the native standard invitation mode with trimmed email recipients, not graceful per-recipient results. Server domain restrictions and invitation limits apply; a failure does not guarantee rollback of invitations already sent. Sending an invitation does not add its recipient as a member.

Password recovery and verification requests do not require authentication and do not attach the client's stored token. They request email messages without changing the password or verifying the account. HTTP success does not prove account existence, mailbox validity or message delivery. Verification can hide email failures; hardened mode can also hide recovery errors. The optional verification redirect is passed to the server: null omits it and an empty string supplies an empty query value.

## Custom emoji management

```csharp
byte[] image = await File.ReadAllBytesAsync("build.png", cancellationToken);
Emoji emoji = await client.CreateEmojiAsync("build", image, "build.png", cancellationToken);
await client.DeleteEmojiAsync(emoji.Id, cancellationToken);
```

Creation uploads the image and the authenticated user's creator ID as multipart form data. Requires `EnableCustomEmoji` and `create_emojis` permission. The server validates image format, dimensions and upload size, lowercases names, and rejects duplicate or built-in emoji names. Deletion requires `delete_emojis`; deleting another user's emoji additionally requires `delete_others_emojis`. HTTP errors are propagated.
