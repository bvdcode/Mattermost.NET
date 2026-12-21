# Messages and threads

[Back to Mattermost.NET](../README.md)

## Send a message

```csharp
await client.CreatePostAsync(channelId, "Hello, World!");
```

Post text supports up to 262,144 Unicode code points, matching Mattermost 12 and later. The same limit applies to post creation, editing, replacement, and ephemeral messages. Supplementary characters such as most emoji count as one code point; combining marks count separately. Server request-size limits also apply. Older servers may reject messages above their own limit, which is returned as a `MattermostClientException`.

## Send a priority message

```csharp
using Mattermost.Enums;

await client.CreatePostAsync(
    channelId,
    "@username Please acknowledge this incident.",
    priority: MessagePriority.Urgent,
    requestedAck: true,
    persistentNotifications: true);
```

Acknowledgement requests require `Important` or `Urgent` priority. Persistent notifications require `Urgent` priority and may also depend on the Mattermost server license, configuration, and mention rules.

## Reply to a thread

```csharp
await client.CreatePostAsync(
    channelId: channelId,
    message: "Thread reply",
    replyToPostId: rootPostId);
```

## Send an ephemeral message

```csharp
Post ephemeral = await client.CreateEphemeralPostAsync(userId, channelId, "Only you can see this",
    cancellationToken: cancellationToken);
```

This method requires `create_post_ephemeral`, normally granted to system administrators. Supply the recipient's actual user ID, not `"me"`. The current account is the author; the server sends the message only to the recipient's WebSocket sessions without storing a normal post. HTTP success alone does not prove delivery to an offline recipient. Message whitespace is preserved, and the usual library message-length limit applies. Optional `replyToPostId` places the message in a thread; `PostProps` supports attachments, including attachment-only messages with empty text.

## Edit a post

```csharp
await client.UpdatePostAsync(postId, "Updated message text");
```

## Partially update a post

```csharp
await client.PatchPostAsync(postId, isPinned: false);
await client.PatchPostAsync(postId, text: "Updated text", cancellationToken: cancellationToken);
await client.PatchPostAsync(postId, fileIds: Array.Empty<string>());
await client.PatchPostAsync(postId, props: new Dictionary<string, object>
{
    ["custom_key"] = "replacement value"
});
```

Only supplied, non-null parameters are sent; omitted fields remain unchanged. `null` means leave the field unchanged, not clear it. Empty text, an empty file list, an empty props dictionary, and `false` are sent as explicit values. Server validation and editing restrictions still apply.

Supplied `props` replace the property bag rather than merging individual keys. Include any existing properties you need to preserve. `hasReactions` changes the post's reaction flag, not individual reactions; use `AddReactionAsync` and `RemoveReactionAsync` to manage reactions.

See Mattermost's [patch post documentation](https://docs.mattermost.com/api/reference/patch-post) for the endpoint contract and permissions.

## Replace a post's editable fields

```csharp
Post post = await client.GetPostAsync(postId);
post.Text = "Replacement message";
Post updated = await client.ReplacePostAsync(post, cancellationToken);
```

This uses `PUT /posts/{post_id}`. It sends the identifier, text, both `IsPinned` and `HasReactions` flags, properties and file identifiers, without sending author, channel, thread, timestamps or other read-only fields. Both flags are written even when `false`; use a current post to preserve them. `HasReactions` is a stored flag, not a command to add or remove reactions.

Properties and file identifiers replace existing values. Empty collections clear them; `null` preserves them on the server. Server-protected properties and editing restrictions still apply. A read followed by replacement can overwrite concurrent changes; use `PatchPostAsync` when you only need to change individual fields.

## Delete a post

```csharp
await client.DeletePostAsync(postId);
```

## Upload a file and attach it to a post

```csharp
var file = await client.UploadFileAsync(channelId, "report.pdf", stream);

await client.CreatePostAsync(
    channelId: channelId,
    message: "Uploaded report",
    files: new[] { file.Id });
```

Pass `progressChanged` to `UploadFileAsync` to track the remaining bytes of a seekable stream or a download from `GetFileStreamAsync` with a known content length. The callback receives 100 only after a successful upload. If the size is unknown, this is the only notification. Exceptions thrown synchronously by the callback do not change the upload result.

## Read channel posts

```csharp
var posts = await client.GetChannelPostsAsync(channelId, perPage: 60);

foreach (var post in posts.Posts.Values)
{
    Console.WriteLine(post.Text);
}
```

## Read a thread

```csharp
var thread = await client.GetThreadPostsAsync(rootPostId);
var cursor = thread.Posts[replyId];
var older = await client.GetThreadPostsAsync(rootPostId, cursor.Id, cursor.CreatedAt);
```

When using `fromPostId`, pass the same post's `CreatedAt` in Unix milliseconds as `fromCreateAt`. Mattermost uses the ID to distinguish posts created in the same millisecond. To read replies before a timestamp alone, use `GetThreadPostsAsync(rootPostId, fromCreateAt: timestamp)`.

## Read selected posts and attachments

```csharp
var selected = await client.GetPostsByIdsAsync(new[] { firstPostId, secondPostId }, cancellationToken);
var pinned = await client.GetPinnedPostsAsync(channelId, cancellationToken);
var files = await client.GetPostFilesAsync(postId, cancellationToken: cancellationToken);
```

Bulk lookup accepts 1–1000 post IDs. Results may omit missing or inaccessible posts and do not preserve the input order; match them by `Post.Id`. Pinned posts use the same `Order` and `Posts` structure as `GetChannelPostsAsync`.

`GetPostFilesAsync` returns file metadata, not file contents. Its optional `includeDeleted: true` flag requires system administrator permissions.

Use `GetFileAsync(file.Id)` for a byte array or `GetFileStreamAsync(file.Id)` to start reading before the download finishes. Each read waits for data for up to the configured `HttpClient.Timeout`. A stalled read throws `TimeoutException`. Dispose the stream after reading. Network streams may not support `Length`, `Position` or `Seek`.

## Post history, location and reminders

```csharp
var history = await client.GetPostEditHistoryAsync(postId, cancellationToken);
var location = await client.GetPostInfoAsync(postId, cancellationToken);
await client.RestorePostVersionAsync(postId, historicalVersionId, cancellationToken);
var readState = await client.MarkPostUnreadAsync("me", postId, cancellationToken: cancellationToken);
await client.SetPostReminderAsync("me", postId, DateTimeOffset.UtcNow.AddHours(1), cancellationToken);
```

Edit history normally requires the post's author and `edit_post` permission. Each historical entry has its own `Id` and an `OriginalId` pointing to the current post; pass the historical `Id` to restore a version. A post without saved history may return HTTP 404. Restoration updates the current post and requires permission to edit it. Server retention and attachment permissions still apply.

`GetPostInfoAsync` returns `PostLocationInfo` from `Mattermost.Models.Posts`: channel/team identifiers, display names and the current user's membership flags, without the post's contents. This information does not grant access to the channel. Direct and group channels have no team information.

`MarkPostUnreadAsync` returns `ChannelReadState` from `Mattermost.Models.Channels`. Its `MessageCount` and `RootMessageCount` are counters at the updated read boundary, not unread totals; use `GetChannelUnreadAsync` for unread counts. `LastViewedAt` is Unix milliseconds. Set `collapsedThreadsSupported: true` when the caller supports collapsed-thread read states. Updating another user's state requires appropriate permissions.

`SetPostReminderAsync` requires access to the post and accepts a `DateTimeOffset`; it sends Unix seconds, discarding subsecond precision. Scheduling the same post for the same user replaces that user's reminder. Cancellation cannot undo a restoration or reminder already accepted by the server.

## Post props and attachments

Mattermost.NET supports Mattermost post props, including attachments and interactive action metadata.

```csharp
using Mattermost.Models.Posts;

var props = new PostProps();
props.Attachments.Add(new PostPropsAttachment
{
    Text = "Attachment text"
});

await client.CreatePostAsync(
    channelId: channelId,
    message: "Message with props",
    props: props);
```

Raw props are also supported when you need to send a custom JSON property bag.

```csharp
var rawProps = new Dictionary<string, object>
{
    ["custom_key"] = "custom value"
};

await client.CreatePostWithRawPropsAsync(
    channelId: channelId,
    message: "Message with raw props",
    rawProps: rawProps);
```

## Scheduled posts

```csharp
ScheduledPost scheduled = await client.CreateScheduledPostAsync(new ScheduledPost
{
    ChannelId = channelId,
    Text = "The maintenance window opens in 15 minutes.",
    ScheduledAt = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeMilliseconds()
}, cancellationToken);

IDictionary<string, IList<ScheduledPost>> queue = await client.GetTeamScheduledPostsAsync(teamId,
    includeDirectChannels: true, cancellationToken: cancellationToken);
scheduled.Text = "The maintenance window opens in 30 minutes.";
scheduled = await client.UpdateScheduledPostAsync(scheduled, cancellationToken);
await client.DeleteScheduledPostAsync(scheduled.Id, cancellationToken);
```

Import `Mattermost.Models.Posts`. Scheduled posts require Mattermost 10.3 or later, a license and an enabled scheduled-post feature. The list is keyed by team ID, with `directChannels` when requested. For full updates, start with a post returned by the server so its owner and creation time are preserved. Servers with weekly recurrence accept `RepeatType = "weekly"` and an IANA `RepeatTimezone`. On updates use `null` to leave recurrence unchanged or an empty `RepeatType` to stop it.

## Post search and saved posts

```csharp
PostSearchResponse teamPosts = await client.SearchTeamPostsAsync(teamId, "incident in:town-square", cancellationToken: cancellationToken);
PostSearchResponse allPosts = await client.SearchPostsAsync("incident", isOrSearch: true, cancellationToken: cancellationToken);
ChannelPostsResponse saved = await client.GetFlaggedPostsAsync("me", channelId: channelId, cancellationToken: cancellationToken);
ChannelPostsResponse unread = await client.GetUnreadPostsAsync("me", channelId, limitBefore: 10, limitAfter: 50, cancellationToken: cancellationToken);
```

Use `Mattermost.Models.Responses` for these response types. Access posts through `Order` and `Posts`; search results also expose `Matches`, which may be null when the backend does not provide matched terms. Search supports Mattermost operators, AND/OR logic, archived channels, and a UTC offset in **seconds** for date searches. Pagination support depends on the server's search backend.

`GetFlaggedPostsAsync` reads the user's saved posts; when both filters are supplied, the channel filter takes precedence. Reading another user's saved or unread posts requires `edit_other_users`. `GetUnreadPostsAsync` requires Mattermost 5.14 or later and returns posts around the oldest unread post, or recent posts when none are unread. It does not mark them read. Limits are 0–200 before and 1–200 at/after the unread boundary.

## PostBuilder

```csharp
using Mattermost.Builders;
using Mattermost.Enums;

await new PostBuilder()
    .ToChannel(channelId)
    .AddText("@username Please acknowledge this incident.")
    .SetPriority(
        MessagePriority.Urgent,
        requestedAck: true,
        persistentNotifications: true)
    .SendMessageAsync(client);
```

## Markdown table builder

```csharp
using Mattermost.Builders;
using Mattermost.Models.Enums;

string table = new TableMarkdownBuilder(3, TableAlignment.Center)
    .AddHeader("Name", "Status", "Score")
    .AddRow("Build", "OK", 100)
    .AddRow("Tests", "OK", 100)
    .ToString();

await client.CreatePostAsync(channelId, table);
```

## Synced drafts

```csharp
Draft? draft = await client.UpsertDraftAsync(new Draft
{
    ChannelId = channelId,
    Text = "Work in progress"
}, cancellationToken);

IList<Draft> drafts = await client.GetDraftsAsync(teamId, cancellationToken);
await client.DeleteDraftAsync(channelId, cancellationToken: cancellationToken);
await client.DeleteDraftAsync(channelId, threadId: rootPostId, cancellationToken: cancellationToken);
```

Synced drafts require the server's `AllowSyncedDrafts` setting and permission to create posts in the channel. All draft methods operate on the authenticated user. `RootId` is empty for a channel draft and is the root post ID for a reply draft. Saving replaces the complete draft; read it first to preserve attachments, properties and priority. Server-owned user IDs, timestamps and metadata are not sent. `Props` and `Priority` use the server's JSON property bags; priority properties are `priority`, `requested_ack` and `persistent_notifications`.

Saving empty `Text` deletes that draft and returns null. `GetDraftsAsync` returns an empty list when there are no drafts, including when the server sends JSON null. Deletion of an absent draft succeeds and does not delete posted messages. Disabled synced drafts return HTTP 501; HTTP errors are propagated.

## Followed threads

```csharp
await client.FollowThreadAsync("me", teamId, rootPostId, cancellationToken);
UserThread thread = await client.GetUserThreadAsync("me", teamId, rootPostId,
    extended: true, cancellationToken: cancellationToken);
UserThreadsResponse followed = await client.GetUserThreadsAsync("me", teamId,
    perPage: 60, excludeDirect: true, cancellationToken: cancellationToken);

thread = await client.UpdateThreadReadAsync("me", teamId, rootPostId,
    DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), cancellationToken);
thread = await client.MarkThreadUnreadAsync("me", teamId, rootPostId, replyPostId, cancellationToken);
await client.UnfollowThreadAsync("me", teamId, rootPostId, cancellationToken);
```

Thread identifiers are root post IDs. These operations require Mattermost 5.29 or later; marking unread from a post requires 6.7 or later. The user must be able to read the thread, and accessing another user's state requires `edit_other_users` permission. Thread metadata is created after the first reply.

`GetUserThreadsAsync` uses `beforeThreadId` or `afterThreadId` cursors, never both. `since` filters membership updates using Unix milliseconds. By default, direct and group message threads are included. `totalsOnly` returns counts without threads; `threadsOnly` returns threads with zero totals. These two flags are mutually exclusive. Empty thread and participant lists may be null. `MarkThreadUnreadAsync` also follows the thread; `MarkAllThreadsReadAsync` changes every followed thread's read state for the team. Unfollowing leaves posts intact. HTTP errors are propagated.
