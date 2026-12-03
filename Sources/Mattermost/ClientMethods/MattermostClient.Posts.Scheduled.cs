using Mattermost.Constants;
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
        public Task<ScheduledPost> CreateScheduledPostAsync(ScheduledPost post, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, object?> body = BuildScheduledPostPayload(post);
            return SendRequestAsync<ScheduledPost>(HttpMethod.Post, Routes.Posts + "/schedule", JsonSerializer.SerializeToElement(body), cancellationToken);
        }

        /// <inheritdoc />
        public Task<IDictionary<string, IList<ScheduledPost>>> GetTeamScheduledPostsAsync(string teamId,
            bool includeDirectChannels = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string id = EscapeReadIdentifier(teamId, nameof(teamId));
            cancellationToken.ThrowIfCancellationRequested();
            string route = Routes.Posts + "/scheduled/team/" + id;
            if (includeDirectChannels)
            {
                route += "?includeDirectChannels=true";
            }
            return SendRequestAsync<IDictionary<string, IList<ScheduledPost>>>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<ScheduledPost> UpdateScheduledPostAsync(ScheduledPost post, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, object?> body = BuildScheduledPostPayload(post);
            string id = EscapeReadIdentifier(post.Id, nameof(post));
            if (string.IsNullOrWhiteSpace(post.UserId) || post.CreatedAt <= 0)
            {
                throw new ArgumentException("Use a scheduled post returned by the server with its owner and creation time.", nameof(post));
            }
            body.Add("id", post.Id.Trim());
            body.Add("user_id", post.UserId.Trim());
            body.Add("create_at", post.CreatedAt);
            return SendRequestAsync<ScheduledPost>(HttpMethod.Put, Routes.Posts + "/schedule/" + id,
                JsonSerializer.SerializeToElement(body), cancellationToken);
        }

        /// <inheritdoc />
        public Task<ScheduledPost> DeleteScheduledPostAsync(string scheduledPostId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string id = EscapeReadIdentifier(scheduledPostId, nameof(scheduledPostId));
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ScheduledPost>(HttpMethod.Delete, Routes.Posts + "/schedule/" + id, cancellationToken: cancellationToken);
        }

        private static Dictionary<string, object?> BuildScheduledPostPayload(ScheduledPost post)
        {
            if (post is null) { throw new ArgumentNullException(nameof(post)); }
            if (string.IsNullOrWhiteSpace(post.ChannelId)) { throw new ArgumentException("A channel identifier is required.", nameof(post)); }
            if (post.ScheduledAt <= 0) { throw new ArgumentException("A positive scheduled delivery time is required.", nameof(post)); }
            if (post.Text is null) { throw new ArgumentException("Scheduled post text cannot be null.", nameof(post)); }
            if (post.Text.Length == 0 && (post.FileIdentifiers is null || post.FileIdentifiers.Count == 0))
            {
                throw new ArgumentException("Provide a message or at least one attachment.", nameof(post));
            }
            ValidatePostMessageLength(post.Text, nameof(post));
            Dictionary<string, object?> body = new Dictionary<string, object?>
            {
                ["channel_id"] = post.ChannelId.Trim(),
                ["root_id"] = post.RootId?.Trim() ?? string.Empty,
                ["message"] = post.Text,
                ["type"] = post.Type,
                ["file_ids"] = post.FileIdentifiers,
                ["props"] = post.Props,
                ["priority"] = post.Priority,
                ["scheduled_at"] = post.ScheduledAt
            };
            if (post.RepeatType is string repeatType)
            {
                body.Add("repeat_type", repeatType);
                body.Add("repeat_timezone", post.RepeatTimezone ?? string.Empty);
            }
            return body;
        }
    }
}
