using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Models.Posts;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public async Task<PostReportPage> GetPostReportAsync(string channelId, string? cursor = null, int perPage = 100, long startTime = 0,
            PostReportTimeField timeField = PostReportTimeField.CreatedAt, bool descending = false, bool includeDeleted = false,
            bool excludeSystemPosts = false, bool includeMetadata = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(channelId)) { throw new ArgumentException("A channel identifier is required.", nameof(channelId)); }
            if (perPage < 1 || perPage > 1000) { throw new ArgumentOutOfRangeException(nameof(perPage)); }
            if (startTime < 0) { throw new ArgumentOutOfRangeException(nameof(startTime)); }
            string nativeTimeField = timeField switch
            {
                PostReportTimeField.CreatedAt => "create_at",
                PostReportTimeField.UpdatedAt => "update_at",
                _ => throw new ArgumentOutOfRangeException(nameof(timeField))
            };
            cancellationToken.ThrowIfCancellationRequested();
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Post, Routes.PostReports,
                new
                {
                    channel_id = channelId.Trim(),
                    cursor = cursor ?? string.Empty,
                    per_page = perPage,
                    start_time = startTime,
                    time_field = nativeTimeField,
                    sort_direction = descending ? "desc" : "asc",
                    include_deleted = includeDeleted,
                    exclude_system_posts = excludeSystemPosts,
                    include_metadata = includeMetadata
                }, cancellationToken).ConfigureAwait(false);
            string? nextCursor = null;
            if (response.TryGetProperty("next_cursor", out JsonElement next) && next.ValueKind != JsonValueKind.Null)
            {
                nextCursor = next.GetProperty("cursor").GetString();
            }
            return new PostReportPage
            {
                Posts = response.GetProperty("posts").Deserialize<List<ReportedPost>>() ?? new List<ReportedPost>(),
                NextCursor = nextCursor
            };
        }
    }
}
