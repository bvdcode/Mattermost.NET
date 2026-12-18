# Files and data management

[Back to Mattermost.NET](../README.md)

## Background jobs

```csharp
var jobs = await client.GetJobsAsync(jobType: "migrations", status: "success", cancellationToken: cancellationToken);
var job = await client.GetJobAsync(jobId, cancellationToken);
var jobsByType = await client.GetJobsByTypeAsync("plugins", cancellationToken: cancellationToken);
```

These read-only methods require Mattermost 4.1+ and permission to read the requested job types. Without a type filter, the server lists only types readable by the session. `Job` in `Mattermost.Models.Jobs` preserves native type/status strings, 64-bit counters, Unix-millisecond timestamps and job-specific string data. Job data may contain sensitive information.

`GetJobsAsync` supports independent type/status filters. `GetJobsByTypeAsync` also accepts `teamId` on servers supporting team-scoped jobs; the server filters by the job's stored team data. Team administrators with `manage_team_access_rules` may read their team's `access_control_sync` jobs without system-wide access. Neither listing starts, cancels or updates jobs.

## Properties and custom profile attributes

```csharp
IList<PropertyField> fields = await client.GetPropertyFieldsAsync("access_control", "user",
    new PropertyFieldQuery { TargetType = "system", PerPage = 60 }, cancellationToken);
IList<PropertyValue> propertyValues = await client.GetPropertyValuesAsync("access_control", "user", userId,
    cancellationToken: cancellationToken);

IList<PropertyField> profileFields = await client.GetCustomProfileAttributeFieldsAsync(cancellationToken);
IDictionary<string, JsonElement> profileValues = await client.GetUserCustomProfileAttributesAsync(userId, cancellationToken);
```

Import `Mattermost.Models.PropertySystem` and `System.Text.Json`. Availability depends on the property group, server features, license, and permissions. Property field lists and searches require a channel, team, or exact scope. For the next page, use the last item's ID and creation time as the cursor. When `Since` is positive, use its update time instead. That mode can include deleted items.

The PATCH value methods take a dictionary of field IDs and native JSON values. Unlisted fields are left unchanged. Use `JsonSerializer.SerializeToElement` to supply a string, an array, or explicit JSON `null` as supported by the field. Field definition patches use `PropertyFieldPatch`, where null properties are omitted.

### Field options

```csharp
PropertyPageOptions? cursor = null;
do
{
    var page = await client.GetPropertyFieldOptionsAsync(groupName, objectType, fieldId, cursor, cancellationToken);
    foreach (var option in page.Options)
    {
        Console.WriteLine(option.Name);
    }
    cursor = page.HasMore
        ? new PropertyPageOptions { CursorId = page.NextCursorId, CursorTimestamp = page.NextCursorCreatedAt }
        : null;
} while (cursor != null);
```

Even an empty page can have a continuation. Use the server cursor, not the last visible option. Option pages do not support `Since`.

`CreatePropertyFieldOptionsAsync` and `PatchPropertyFieldOptionsAsync` accept 1–200 named options. Include the ID on updates. A null `Color`, `Attributes` or `Parents` leaves it unchanged; an empty string, dictionary or list clears it. Graph parents are names. `DeletePropertyFieldOptionsAsync` takes 1–200 option IDs.

### Global attributes and missing channel values

```csharp
var listing = await client.SearchGlobalAttributesAsync(resourceType: "channel", cancellationToken: cancellationToken);
var preview = await client.GetNewChannelAttributeComplianceSummaryAsync(cancellationToken);
var summary = await client.GetChannelAttributeComplianceSummaryAsync(fieldId, cancellationToken);
var missing = await client.GetChannelsMissingAttributeValueAsync(fieldId, page: 0, cancellationToken: cancellationToken);
```

The missing-value operations require the Channel Attributes feature, an eligible license and system management permission. Existing fields must be system-scoped channel attributes in `access_control` and editable by the caller. Review `summary.MessagePreview` and `summary.NotifyCooldownMilliseconds` before calling `NotifyChannelAdminsOfMissingAttributeAsync(fieldId, cancellationToken)`. This queues direct messages. The result reports queue counts and whether the batch was truncated, not delivery.

## Data retention

```csharp
GlobalRetentionPolicy globalPolicy = await client.GetGlobalRetentionPolicyAsync(cancellationToken);
RetentionPolicyPage<RetentionPolicy> policies = await client.GetRetentionPoliciesAsync(page: 0, cancellationToken: cancellationToken);
RetentionPolicyPage<ChannelRetentionPolicy> myChannelPolicies = await client.GetChannelRetentionPoliciesForUserAsync("me",
    cancellationToken: cancellationToken);
```

Import `Mattermost.Models.Retention`. Granular policy operations require an eligible license and the corresponding policy permissions. Policy reads return assignment counts, and the team and channel methods list, search, add, or remove assignments. When patching a policy, omit an argument to keep its current value. Passing an assignment list replaces that scope's assignments, and an empty list clears them. A negative `postDurationDays` means the policy retains posts indefinitely.

## Compliance reports

```csharp
ComplianceReport report = await client.CreateComplianceReportAsync("Quarterly review", startAt, endAt,
    cancellationToken: cancellationToken);
report = await client.GetComplianceReportAsync(report.Id, cancellationToken);
if (report.Status == "finished")
{
    byte[] archive = await client.DownloadComplianceReportAsync(report.Id, cancellationToken);
}
```

Import `Mattermost.Models.Compliance`. The interval uses Unix milliseconds. Report generation is asynchronous. The feature must be enabled and licensed. Creating, viewing and downloading reports each require the corresponding permission.

## Reports and job results

```csharp
PostReportPage page = await client.GetPostReportAsync(channelId, includeMetadata: true, cancellationToken: cancellationToken);
if (page.NextCursor is string cursor)
{
    page = await client.GetPostReportAsync(channelId, cursor: cursor, includeMetadata: true, cancellationToken: cancellationToken);
}
```

Import `Mattermost.Models.Posts`. Post reporting requires a system administrator and an Enterprise license. Pass the cursor unchanged with the same channel ID. The cursor carries the original filters, but each request can choose the page size and whether to include metadata. `StartUserReportExportAsync` requires a Professional license or higher. It starts a background export and returns no job ID. `DownloadJobResultsAsync` returns ZIP bytes from a downloadable compliance export job; Mattermost does not use that endpoint for user report exports.

## Job management

```csharp
Job job = await client.CreateJobAsync(jobType, jobData, cancellationToken);
await client.CancelJobAsync(job.Id, cancellationToken);
```

`Job` is in `Mattermost.Models.Jobs`; `JobStatusUpdate` is in `Mattermost.Enums`. Job types and data keys are defined by the server and its installed workers. Creation sends only the type and an optional string map; the server assigns identity, timestamps and initial status. Map keys/values are preserved and copied before authentication. A created job can begin changing server data immediately; request cancellation does not undo an already-created job or its completed work. Creation/cancellation require permission to create that job type; status updates require permission to manage it.

Cancellation turns a pending job directly into `canceled`; running jobs receive a cancellation request. A terminal job cannot be canceled again. Alternatively, use `UpdateJobStatusAsync(job.Id, JobStatusUpdate.CancelRequested)` to request cancellation through the status endpoint. Status updates support only `Pending`, `CancelRequested` and `Canceled`. The server checks transitions by default; explicit `force: true` bypasses those checks, not permissions, and can unexpectedly requeue or cancel work. `CancelRequested` also cancels a pending job immediately. These methods do not wait for completion or worker shutdown; use `GetJobAsync` to read the actual state.

## Export archives

```csharp
IList<string> exports = await client.GetExportsAsync(cancellationToken);
byte[] archive = await client.DownloadExportAsync(exportName, cancellationToken);
await client.DeleteExportAsync(exportName, cancellationToken);
```

These methods require a system administrator and Mattermost 5.33+. Pass the exact filename returned by listing; surrounding spaces are preserved, and paths and control characters are rejected. Downloads buffer the complete archive in memory, so allow enough memory for its size and treat workspace export data as sensitive. Deleting an absent file succeeds; downloading one returns the native HTTP 404 error. Deletion removes only the archive, not its job or the source workspace data. Listing does not create an export or wait for a running export job.

## Import archives

```csharp
IList<string> imports = await client.GetImportsAsync(cancellationToken);
// Delete only the archive selected by the application:
await client.DeleteImportAsync(importName, cancellationToken);
```

These methods require Mattermost 5.31+. Listing requires a system administrator; deletion requires `manage_system`. The list contains filenames from the server's import directory, excluding unfinished uploads. Pass the exact returned name to deletion: names are not trimmed, paths and control characters are rejected, and the native delete route accepts only lowercase `.zip` names. An absent archive can be deleted repeatedly without error. Neither method starts import processing or removes already-imported users/posts.

## File previews and profile images

```csharp
byte[] preview = await client.GetFilePreviewAsync(fileId, cancellationToken);
byte[] thumbnail = await client.GetFileThumbnailAsync(fileId, cancellationToken);
byte[] profileImage = await client.GetUserImageAsync("me", cancellationToken);
byte[] defaultImage = await client.GetDefaultUserImageAsync("me", cancellationToken);
string publicLink = await client.GetPublicFileLinkAsync(fileId, cancellationToken);
```

Image methods return the complete image as bytes. File reads require permission to read the channel or ownership of the upload. A missing preview or thumbnail produces the server's error, without substituting the original file. User-image reads require authentication and permission to view the user; the default-image endpoint requires Mattermost 5.5 or later.

To change a profile image or team icon:

```csharp
byte[] image = await File.ReadAllBytesAsync("icon.png", cancellationToken);
await client.SetUserImageAsync("me", image, "icon.png", cancellationToken);
await client.SetTeamImageAsync(teamId, image, "icon.png", cancellationToken);
byte[] teamImage = await client.GetTeamImageAsync(teamId, cancellationToken);
await client.DeleteUserImageAsync("me", cancellationToken);
await client.DeleteTeamImageAsync(teamId, cancellationToken);
```

Image writes use multipart uploads and require configured file storage. The server validates image format, dimensions and size. Profile-image changes require permission to edit the user; changing a bot image requires its owner's or an administrator's access, not just the bot's own token. Locked or externally synchronized images may be rejected. Removing a profile image restores the generated default. Team-icon management requires `manage_team`; upload/download require Mattermost 4.9+, removal 4.10+. Removing a team icon resets its metadata, but the stored image may remain downloadable; a team without a stored image returns HTTP 404.

Public file links must be enabled on the server. Anyone who has the returned URL can download the file without authentication; share it only when public access is intended. HTTP errors from these methods use `MattermostClientException`, including the status, response body, URL, and method.

Use the file ID and the URL-decoded `h` query parameter from a public link on the client's configured server. Both requests work without authentication.

```csharp
FileHeaders publicHeaders = await client.GetPublicFileHeadersAsync(fileId, publicLinkHash, cancellationToken);
byte[] publicFile = await client.GetPublicFileAsync(fileId, publicLinkHash, cancellationToken);
```

To inspect a file without downloading its content:

```csharp
FileHeaders headers = await client.GetFileHeadersAsync(fileId, cancellationToken);
FileHeaders previewHeaders = await client.GetFilePreviewHeadersAsync(fileId, cancellationToken);
FileHeaders thumbnailHeaders = await client.GetFileThumbnailHeadersAsync(fileId, cancellationToken);
```

These methods issue `HEAD` requests and return available content type, length, disposition, modification time and ETag headers. Optional headers may be absent. Missing images and permission errors are propagated; a `HEAD` error response may have no JSON body.

For a resumable attachment upload (Mattermost 5.28+):

```csharp
UploadSession upload = await client.CreateUploadAsync(channelId, "report.txt", data.LongLength, cancellationToken);
FileDetails? completed = await client.UploadDataAsync(upload.Id, data, cancellationToken);
```

`FileHeaders`, `UploadSession` and `FileDetails` are in `Mattermost.Models`. File attachments must be enabled and the account must have `upload_file` permission. `CreateUploadAsync` creates an attachment session, not an administrative import. `UploadDataAsync` sends a binary chunk and returns null for an incomplete upload (`204`), or file details when the file is complete. The first partial chunk must be at least 5 MiB; a smaller file can be uploaded in one complete chunk. Chunks must not be sent concurrently for the same session.

To resume, call `GetUploadAsync` and send bytes starting at its `FileOffset`. Read this offset again after an interrupted request rather than assuming how many bytes reached the server. The server removes the session on completion, so keep the returned file details. Uploading does not create a post; pass the completed file's ID to `CreatePostAsync`. The input chunk is copied before authentication and is not modified by the client.

## File search

```csharp
using Mattermost.Models.Responses;

FileSearchResponse teamFiles = await client.SearchTeamFilesAsync(teamId, "report in:documents ext:pdf",
    cancellationToken: cancellationToken);
FileSearchResponse allFiles = await client.SearchFilesAsync("report ext:pdf", cancellationToken: cancellationToken);
```

File search must be enabled. Team search requires Mattermost 5.34 or later and `view_team`; global search requires 10.2 or later. Results are filtered by the current account's access. Use `Order` to display files and `FileInfos` to look up their existing `FileDetails` metadata.

Both methods support AND/OR terms, archived channels, zero-based pages, positive page sizes and a UTC offset in seconds for date filters. Pagination depends on the search backend; file-content matching requires enabled content extraction. Use team search when filtering an ordinary channel by name. On the test server, unqualified `in:channel` in global search returned the same empty result through the client and a direct request.
