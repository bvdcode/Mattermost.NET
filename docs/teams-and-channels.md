# Teams and channels

[Back to Mattermost.NET](../README.md)

## Read teams and memberships

```csharp
IList<TeamMember> memberships = await client.GetUserTeamMembersAsync("me", cancellationToken);
IList<TeamMember> members = await client.GetTeamMembersAsync(teamId, page: 0, perPage: 100,
    sortByUsername: true, excludeDeletedUsers: true, cancellationToken: cancellationToken);
TeamMember member = await client.GetTeamMemberAsync(teamId, "me", cancellationToken);
IList<TeamMember> selectedMembers = await client.GetTeamMembersByIdsAsync(teamId, userIds, cancellationToken);
TeamStats stats = await client.GetTeamStatsAsync(teamId, cancellationToken);
bool exists = await client.TeamExistsAsync("team-name", cancellationToken);
TeamUnread unread = await client.GetTeamUnreadAsync(teamId, "me", cancellationToken);
IList<TeamUnread> otherTeamsUnread = await client.GetUserTeamsUnreadAsync("me", excludeTeamId: teamId,
    includeCollapsedThreads: true, cancellationToken: cancellationToken);
```

`TeamMember` describes membership and roles, not the user's profile. Use `GetUserAsync(member.UserId)` for a profile. Reading team members and statistics requires permission to view the team; server visibility restrictions still apply. The server may hide another member's role fields and return `-1` for `DeletedAt`. A missing single membership produces an API error.

Membership pages are zero-based and contain 1–200 entries. Bulk lookup takes a nonempty collection of actual user IDs, not `"me"`; match results by `UserId` because missing or inaccessible members may be omitted and input order is not preserved. `GetUserTeamMembersAsync` reads memberships across teams, whereas `GetUserTeamsAsync` returns the team objects themselves.

`TeamExistsAsync` uses the team's URL name, not its display name. It returns false for a missing team or a team hidden from the current user; HTTP errors are propagated.

`TeamStats` reports total and active membership counts. `TeamUnread` contains unread message, mention, root-post and followed-thread counters. All counts are 64-bit (`long`). Unread reads do not mark messages as read. `includeCollapsedThreads: true` requests followed-thread counts from servers supporting collapsed threads; reading another user's all-team unread counts requires system administrator permissions.

## Work with channels

```csharp
var channel = await client.GetChannelAsync(channelId);
var found = await client.FindChannelByNameAsync(teamId, "town-square");
var direct = await client.CreateDirectChannelAsync(userId);
```

## Read channels and memberships

```csharp
var channels = await client.GetUserChannelsAsync("me", cancellationToken: cancellationToken);
var members = await client.GetChannelMembersAsync(channelId, page: 0, perPage: 60, cancellationToken: cancellationToken);
var membership = await client.GetChannelMemberAsync(channelId, userId, cancellationToken);

IList<ChannelUserInfo> selectedMembers = await client.GetChannelMembersByIdsAsync(channelId, userIds, cancellationToken);
IList<Channel> teamChannels = await client.GetUserTeamChannelsAsync("me", teamId,
    includeDeleted: true, lastDeleteAt: 0, cancellationToken: cancellationToken);
IList<ChannelUserInfo> teamMemberships = await client.GetUserTeamChannelMembersAsync("me", teamId, cancellationToken);
ChannelStats stats = await client.GetChannelStatsAsync(channelId, cancellationToken: cancellationToken);
ChannelUnread unread = await client.GetChannelUnreadAsync(channelId, "me", cancellationToken);
IList<string> timezones = await client.GetChannelTimezonesAsync(channelId, cancellationToken);
```

`GetUserChannelsAsync` requires Mattermost 6.1 or later and returns the user's channels across all teams, including direct and group chats. Reading another user's channels requires `edit_other_users` permission. Archived channels are excluded by default; set `includeDeleted: true` to include them. The optional `lastDeleteAt` Unix timestamp in milliseconds filters archived channels only when that flag is enabled.

Membership reads require `read_channel` permission. Pages are zero-based and the page size must be 1–200. These methods return `ChannelUserInfo` (membership roles, counters, and notification settings), not user profiles; use `GetUserAsync(membership.UserId)` for the profile. A missing membership is reported as an API error, not `null`.

`ChannelUserInfo.LastViewedAt`, `MessageCount`, and `MentionCount` are 64-bit (`long`) values. The server may return `-1` for another member's `LastViewedAt` and `UpdatedAt` when those timestamps are hidden.

`GetChannelMembersByIdsAsync` takes a nonempty collection of actual user IDs, not `"me"`. Missing members may be omitted and input order is not preserved; match results by `UserId`.

`GetUserTeamChannelsAsync` returns the user's channels in one team, plus direct and group chats that have no team. It accepts the same archived-channel filters as `GetUserChannelsAsync`. `GetUserTeamChannelMembersAsync` returns membership records for those channels; reading another user's memberships requires system administrator permissions and permission to view the team.

`ChannelStats` contains active member and guest counts, pinned post count, and file count. Set `excludeFilesCount: true` to skip counting files; supporting servers return `-1` for `FilesCount`. `ChannelUnread` contains message, mention, root-post and urgent-mention counters. These counters are 64-bit (`long`). Reading unread counts does not mark messages as read and requires permission to access the user and read the channel.

`GetChannelTimezonesAsync` requires Mattermost 5.6 or later and `read_channel` permission. It returns timezone names as reported by the server, or an empty list when members have no timezone configured.

## Discover channels as an administrator

```csharp
ChannelListResponse page = await client.GetAllChannelsAsync(page: 0, perPage: 60,
    includeDeleted: true, cancellationToken: cancellationToken);
ChannelListResponse matches = await client.SearchAllChannelsAsync("project", teamIds: new[] { teamId },
    channelType: ChannelType.Private, cancellationToken: cancellationToken);
```

These methods list or search public and private channels across teams, not just the current user's memberships. They require a system console permission to read channels, manage groups, or read retention policies. Pages are zero-based with 1–200 entries. `Channels` contains `ChannelWithTeamData` with team URL name, display name and update time; `TotalCount` counts all matching channels rather than only the page.

Archived channels are excluded unless `includeDeleted` is true. `excludeDefaultChannels` excludes configured default channels. Search trims the term; an empty term matches all channels. `channelType` accepts Public, Private or null for both. Team filtering requires Mattermost 5.26 or later; null or an empty team list imposes no team filter. Native paging fields are sent in JSON with `system_console=true`.

## Edit and find channels

```csharp
Channel channel = await client.GetChannelAsync(channelId);
channel.Header = "New header";
channel = await client.UpdateChannelAsync(channel, cancellationToken);
channel = await client.PatchChannelAsync(channelId, purpose: "", cancellationToken: cancellationToken);
channel = await client.UpdateChannelPrivacyAsync(channelId, ChannelType.Private, cancellationToken);
channel = await client.RestoreChannelAsync(channelId, cancellationToken);

IList<Channel> selected = await client.GetPublicChannelsByIdsAsync(teamId, channelIds, cancellationToken);
IList<Channel> matches = await client.SearchTeamChannelsAsync(teamId, "channel-name", cancellationToken);
IList<Channel> archived = await client.GetDeletedChannelsAsync(teamId, perPage: 100, cancellationToken: cancellationToken);
IList<Channel> privateChannels = await client.GetPrivateChannelsAsync(teamId, perPage: 100, cancellationToken: cancellationToken);
```

`UpdateChannelAsync` sends the channel's ID, name, display name, header, and purpose; other properties are not sent. Header and purpose replace the stored values. For a partial change, use `PatchChannelAsync`: `null` omits a field, while `""` clears header or purpose. Channel name and display-name validity are enforced by the server. Metadata edits require the appropriate public/private channel-management permission; direct and group channels have additional restrictions.

Privacy conversion accepts only `Public` and `Private`, requires Mattermost 5.16 or later and the corresponding conversion permission. Restoration requires permission to manage the channel's team. Archived-channel pages require `list_team_channels`; private-channel pages require `manage_system` and Mattermost 5.26 or later. Page sizes are 1–200.

Bulk lookup returns only active public channels in the requested team and requires `view_team`. Missing IDs may be omitted; a batch with no matches produces an API error. Team search matches channel name or display name; users without `list_team_channels` are limited to their memberships on Mattermost 5.16 or later. HTTP errors are propagated.

## Move and convert channels

```csharp
Channel moved = await client.MoveChannelAsync(channelId, destinationTeamId, cancellationToken: cancellationToken);
Channel converted = await client.ConvertGroupMessageToChannelAsync(groupChannelId, teamId,
    "project-chat", "Project chat", cancellationToken);
```

`MoveChannelAsync` requires Mattermost 5.26+ and `manage_system`. It moves a public or private channel, retaining its identifier and messages. Active members must belong to the destination team; `force: true` removes members who do not. The server may remove deactivated members even with `force: false`, and updates related threads, sidebar categories and channel webhooks. An error does not guarantee rollback of server changes.

`ConvertGroupMessageToChannelAsync` turns a group message into a private channel without copying it. Supply a team shared by all participants, plus the new channel name and display name. The caller must be a non-guest group member with `create_private_channel` permission in that team, and becomes channel administrator. IDs and names are trimmed; other validity rules are enforced by the server.

## Manage team lifecycle and memberships

```csharp
Team team = await client.GetTeamAsync(teamId);
team.Description = "Project discussion";
team = await client.UpdateTeamAsync(team, cancellationToken);
team = await client.UpdateTeamPrivacyAsync(teamId, TeamType.InviteOnly, cancellationToken);
IList<TeamMember> members = await client.AddTeamMembersAsync(teamId, new[] { userId }, cancellationToken);
await client.UpdateTeamMemberSchemeRolesAsync(teamId, userId, schemeUser: true, schemeAdmin: false,
    cancellationToken: cancellationToken);
await client.RemoveTeamMemberAsync(teamId, userId, cancellationToken);
await client.DeleteTeamAsync(teamId, cancellationToken: cancellationToken);
team = await client.RestoreTeamAsync(teamId, cancellationToken);
```

`UpdateTeamAsync` sends complete writable metadata; read the team first to avoid clearing fields. `UpdateTeamPrivacyAsync` changes privacy and open-invitation settings together. Team management requires `manage_team`, invitation changes also require `invite_user`, and membership role changes require `manage_team_roles`.

`DeleteTeamAsync` is a reversible soft deletion by default. `permanent: true` irreversibly removes the team and its data and requires the `EnableAPITeamDeletion` server setting. Restore requires Mattermost 5.24 or later. Removing a team member also removes their channel memberships.

Batch member addition accepts at most 256 actual user IDs, not `me`. Match returned memberships by `UserId`; an error does not guarantee rollback of users already added. This method uses the normal fail-on-error endpoint mode. `RegenerateTeamInviteIdAsync` returns the updated team and invalidates its previous invite ID. `GetTeamInviteInfoAsync` requires an open team and returns only `Id`, `Name`, `DisplayName` and `Description`, without authentication; it does not return complete metadata for an update. HTTP errors are propagated.

```csharp
TeamMember membership = await client.JoinTeamFromInviteAsync(inviteId: inviteId, cancellationToken: cancellationToken);
// For an email invitation, pass token instead of inviteId.
```

`JoinTeamFromInviteAsync` joins as the authenticated user and requires exactly one argument: a reusable team invitation ID or an email invitation token. Both are trimmed and query-escaped; the request has no JSON body. Guests cannot use reusable invitation IDs. The server validates invitation expiry, team restrictions and membership eligibility. Treat invitation tokens as secrets.

## Update channel membership settings and read state

```csharp
await client.UpdateChannelMemberRolesAsync(channelId, userId, "channel_user channel_admin", cancellationToken);
await client.UpdateChannelMemberSchemeRolesAsync(channelId, userId, schemeUser: true, schemeAdmin: true,
    cancellationToken: cancellationToken);
await client.UpdateChannelMemberNotifyPropsAsync(channelId, "me",
    new Dictionary<string, string> { ["desktop"] = "mention" }, cancellationToken);
ChannelViewResponse viewed = await client.ViewChannelAsync("me", channelId,
    collapsedThreadsSupported: true, cancellationToken: cancellationToken);
ChannelViewResponse read = await client.MarkChannelsReadAsync("me", new[] { channelId }, cancellationToken);
IDictionary<string, long> counts = await client.GetChannelsMemberCountsAsync(new[] { channelId }, cancellationToken);
IList<Channel> groups = await client.SearchGroupChannelsAsync("member name", cancellationToken);
```

Role updates require `manage_channel_roles` in the channel. Scheme roles replace all supplied flags; `schemeGuest` and `schemeUser` are mutually exclusive. Notification updates change only supplied settings, whose values are strings. Unsupported keys may be ignored by the server.

Viewing a channel and marking channels read are writes, not metadata reads: they affect unread counters, push notifications and, where enabled, thread read state. `ViewChannelAsync` accepts an empty channel ID to report loss of focus; a null previous channel ID is omitted. `ChannelViewResponse` is in `Mattermost.Models.Responses`. View times and member counts are 64-bit values; times are Unix milliseconds, and the view-time map may be null when nothing was updated. Match bulk counts by channel ID; missing channels may be omitted. Group search matches member names in the current user's group channels and returns an empty list when nothing matches. HTTP errors are propagated.

## Manage sidebar categories

```csharp
using Mattermost.Models.Channels;

OrderedSidebarCategories sidebar = await client.GetSidebarCategoriesAsync("me", teamId, cancellationToken);
SidebarCategory category = await client.CreateSidebarCategoryAsync(new SidebarCategory
{
    UserId = client.CurrentUserInfo.Id,
    TeamId = teamId,
    Type = "custom",
    DisplayName = "Project channels",
    Sorting = "manual",
    ChannelIds = new List<string> { channelId }
}, cancellationToken);
category.Collapsed = true;
category = await client.UpdateSidebarCategoryAsync(category, cancellationToken);
IList<string> order = await client.GetSidebarCategoryOrderAsync("me", teamId, cancellationToken);
await client.UpdateSidebarCategoryOrderAsync("me", teamId, order, cancellationToken);
```

Sidebar category operations require Mattermost 5.26 or later and access to the team. Reads, ordering, and deletion accept the `me` alias; category objects must contain actual user and team identifiers. Accessing another user's sidebar requires `edit_other_users` permission.

`GetSidebarCategoriesAsync` returns an object containing `Categories` and `Order`. Updates replace writable settings of supplied categories: read them first to preserve settings and channel order. Bulk update leaves unspecified categories intact; moving a channel requires supplying both its source and destination categories. Category type and sort position are server-owned, and only custom categories can be renamed or deleted. Direct-message category channel IDs and mute settings cannot be replaced this way. Reordering requires every category ID exactly once, including built-in categories; these IDs are not necessarily ordinary Mattermost IDs. The server filters inaccessible channels, and changing a category's mute setting also affects its channels. An empty category may have a null `ChannelIds` list. HTTP errors are propagated.

## Work with calls

```csharp
bool callActive = await client.GetCallActiveAsync(channelId);

if (callActive)
{
    await client.EndCallAsync(channelId);
}
```

These methods require the Mattermost Calls plugin. `EndCallAsync` expects a channel identifier, despite the route parameter being named `call_id` by the plugin. Ending a call also requires host permissions.

## Replace channel membership

```csharp
IList<ChannelMembersUpdateResult> batches = await client.SetChannelMembersAsync(
    channelId, new[] { firstUserId, secondUserId },
    channelAdmins: null, batchSize: 100, batchDelayMilliseconds: 500,
    cancellationToken: cancellationToken);
foreach (ChannelMemberUpdateError failure in batches.SelectMany(batch => batch.Errors))
{
    Console.WriteLine(failure.Error);
}
```

Import `Mattermost.Models.Responses`. Requires Mattermost 11.7 or later and `manage_system`. This replaces the complete membership: users not listed are removed first. Direct/group, group-constrained and membership-policy-controlled channels are rejected. An empty desired membership is allowed for public channels, but rejected for private channels.

`channelAdmins: null` preserves existing admin roles for remaining members. An empty list removes all channel admin roles. A nonempty list sets roles declaratively and automatically includes those administrators in membership, even if omitted from `members`. Both collections are copied before authentication; the server validates and deduplicates IDs. Batch size is 1–1000; native inter-batch delay is 0–10000 milliseconds. The server enforces its 12 MB request-body limit.

Updates are not atomic: inspect every batch's `Errors`, and read back actual membership when needed. Per-user failures can accompany HTTP success and successful changes to other users. A terminal streamed error throws `MattermostClientException`, even with HTTP 200; `ResponseJson` retains the complete response, including earlier batches. The SDK buffers native NDJSON results without retrying or rolling back. Large updates may require a longer supplied `HttpClient.Timeout`. Cancellation cannot undo changes already applied. An unchanged admin reconciliation can return an empty batch list.

## Channel bookmarks

```csharp
ChannelBookmark bookmark = await client.CreateChannelBookmarkAsync(channelId, new ChannelBookmark
{
    DisplayName = "Runbook",
    Type = "link",
    LinkUrl = "https://example.org/runbook"
}, cancellationToken);

await client.UpdateChannelBookmarkAsync(channelId, bookmark.Id, new ChannelBookmarkPatch { DisplayName = "On-call runbook" }, cancellationToken);
await client.ReorderChannelBookmarkAsync(channelId, bookmark.Id, 0, cancellationToken);
IList<ChannelBookmark> bookmarks = await client.GetChannelBookmarksAsync(channelId, cancellationToken: cancellationToken);
await client.DeleteChannelBookmarkAsync(channelId, bookmark.Id, cancellationToken);
```

Import `Mattermost.Models.Channels`. Bookmarks require Mattermost 9.5 or later, a license and channel permissions. Use `Type = "file"` with `FileId` for an attachment. A patch omits null properties. An empty `Emoji` or `ImageUrl` clears it. Check the patch result for the updated record and any deleted record it replaced. Pass `bookmarksSince` in Unix milliseconds to read changes, including deleted bookmarks.

## Channel views

```csharp
ChannelViewPage views = await client.GetChannelViewsAsync(channelId, includeTotalCount: true,
    cancellationToken: cancellationToken);
```

Import `Mattermost.Models.Channels`. Channel views require the `IntegratedBoards` feature flag. `TotalCount` is null unless requested. `GetPostsForChannelViewAsync` can include property values from a specific property group. In Mattermost's current view API, this route pages through the channel's posts without applying the view's filters.

## Shared channels

```csharp
IList<SharedChannel> channels = await client.GetSharedChannelsAsync(teamId, cancellationToken: cancellationToken);
IList<RemoteClusterInfo> connectedServers = await client.GetSharedChannelRemotesAsync(channelId, cancellationToken);
```

Import `Mattermost.Models.Federation`. These methods require server federation. Listing depends on the caller's channel access, and inviting or uninviting a remote requires permission to manage shared channels. `UninviteRemoteClusterFromChannelAsync` returns `false` if Mattermost reports that the share did not exist.

## Channel administration

```csharp
UsersWithGroupsPage members = await client.GetChannelMembersOutsideGroupsAsync(channelId, new[] { groupId },
    cancellationToken: cancellationToken);
IList<ChannelModeration> roles = await client.GetChannelModerationsAsync(channelId, cancellationToken);
```

Import `Mattermost.Models.Channels` and `Mattermost.Models.Users`. The channel and team membership queries return members outside the specified groups and a total count. When patching moderation, supply a permission name and only the guest or member values to change. A null role value leaves it unchanged. Moderation and group counts require a license. Managed categories and per-member autotranslation also require their respective server features.

## Groups

```csharp
Group group = await client.CreateGroupAsync("responders", "Incident responders", userIds,
    cancellationToken: cancellationToken);
group = await client.PatchGroupAsync(group.Id, description: "On-call responders",
    cancellationToken: cancellationToken);
GroupMemberList members = await client.GetGroupMembersAsync(group.Id,
    cancellationToken: cancellationToken);
await client.AddGroupMembersAsync(group.Id, additionalUserIds, cancellationToken);

GroupSyncable link = await client.LinkGroupToTeamAsync(directoryGroupId, teamId,
    autoAdd: true, cancellationToken: cancellationToken);
link = await client.PatchGroupTeamAsync(directoryGroupId, teamId,
    schemeAdmin: false, cancellationToken: cancellationToken);
```

Group operations require a supporting license. Custom group creation additionally requires `EnableCustomGroups` and `create_custom_group`; it always creates a mentionable group. Metadata changes, member management, soft deletion and restoration require the corresponding custom-group permissions. Directory groups require LDAP group support and native system-console or resource permissions. The server controls visibility and validates mention names. Group sources remain strings so plugin-defined sources can be read.

`PatchGroupAsync` sends only supplied fields: null omits a field, false is an explicit value, and an empty description clears it. Custom groups cannot disable mentions. Member reads return user profiles and `TotalMemberCount`; addition and removal return membership rows, not profiles. Empty name/member batches are allowed. Inputs and search options are copied before authentication. Member additions do not directly add users to teams or channels.

Directory links synchronize memberships and optionally administrator roles asynchronously. HTTP completion does not mean synchronization has finished. Supply `autoAdd` and `schemeAdmin` explicitly when creating or replacing links; omitted values follow the server's linking behavior. Link patches preserve omitted fields. Unlinking can remove memberships controlled by that group. Channel/team association responses contain `TotalGroupCount`, while `GetTeamChannelGroupsAsync` returns a map of channel identifiers to group associations. `paginate: false` requests the complete native result.

For a team without group constraints, `LinkGroupToChannelAsync` can also create or update the group's link to the team containing that channel. This may change the parent-team link's `AutoAdd` and `SchemeAdmin` flags. These side effects are native Mattermost behavior; inspect the team's group links when those settings matter.

Request, response, optional-field, paging and cancellation tests cover all 25 methods. On the unlicensed Mattermost 12.0.0 test server, all methods returned native HTTP 501 license errors, matching independent HTTP requests for administrator and bot accounts; server configuration was unchanged. Successful group mutations and membership synchronization were not verified live.

## Team management

```csharp
Team team = await client.CreateTeamAsync("support", "Support", TeamType.InviteOnly, cancellationToken);
team = await client.PatchTeamAsync(team.Id, description: "Customer support", cancellationToken: cancellationToken);
IList<Team> teams = await client.SearchTeamsAsync("support", cancellationToken: cancellationToken);
TeamMember member = await client.AddTeamMemberAsync(team.Id, userId, cancellationToken);
```

Use `Mattermost.Enums` for `TeamType` and `Mattermost.Models.Teams` for team models. Creating a team requires `create_team`; edits require `manage_team`; adding another user requires `add_user_to_team`. `AddTeamMemberAsync` requires an actual user ID, not `"me"`.

`PatchTeamAsync` leaves null parameters unchanged. Empty descriptions, company names, or allowed domains clear those values, and `allowOpenInvite: false` disables open invitations. Team names and membership type are not changed by this method. Search returns the unpaged list visible to the current user.

## Channel suggestions and upload discovery

```csharp
var channels = await client.AutocompleteChannelsAsync(teamId, "town", cancellationToken);
var searchFilters = await client.AutocompleteChannelsForSearchAsync(teamId, "town", cancellationToken);
var commonTeams = await client.GetChannelMembersCommonTeamsAsync(groupChannelId, cancellationToken);
var uploads = await client.GetUserUploadsAsync("me", cancellationToken);
```

Autocomplete accepts an empty name for initial suggestions, respects channel visibility and may include archived channels. Search suggestions include the current user's channels, including direct/group channels in that team context. Common-team lookup supports direct and group message channels, requires Mattermost 9.1 or later and is not available to guests.

`GetRecommendedChannelsAsync` returns attribute-based public-channel recommendations when Enterprise Advanced and attribute-based access control are enabled; it returns an empty list when that feature is unavailable. `GetUserUploadsAsync` (Mattermost 5.28+) lists only the current user's incomplete upload sessions. Administrators cannot use it to list someone else's uploads. Completed sessions are removed by the server. HTTP errors are propagated.
