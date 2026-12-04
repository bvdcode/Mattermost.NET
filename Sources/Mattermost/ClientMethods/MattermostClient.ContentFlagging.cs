using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Models.ContentFlagging;
using Mattermost.Models.PropertySystem;
using Mattermost.Models.Users;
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
        public Task<ContentFlaggingConfig> GetContentFlaggingConfigAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<ContentFlaggingConfig>(HttpMethod.Get, Routes.ContentFlagging + "/config",
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task UpdateContentFlaggingConfigAsync(ContentFlaggingConfig config, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (config is null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            return SendRequestAsync(HttpMethod.Put, Routes.ContentFlagging + "/config",
                JsonSerializer.SerializeToElement(config), cancellationToken);
        }

        /// <inheritdoc />
        public Task<ContentFlaggingReportingOptions> GetContentFlaggingReportingOptionsAsync(string? teamId = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.ContentFlagging + "/flag/config";
            if (teamId is object)
            {
                route += "?team_id=" + EscapeReadIdentifier(teamId, nameof(teamId));
            }
            return SendRequestAsync<ContentFlaggingReportingOptions>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public async Task<bool> GetTeamContentFlaggingEnabledAsync(string teamId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.ContentFlagging + "/team/" + EscapeReadIdentifier(teamId, nameof(teamId)) + "/status";
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Get, route,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return response.GetProperty("enabled").GetBoolean();
        }

        /// <inheritdoc />
        public Task FlagPostAsync(string postId, string reason, string? comment = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = FlaggedPostRoute(postId) + "/flag";
            if (string.IsNullOrWhiteSpace(reason))
            {
                throw new ArgumentException("A reason for flagging the post is required.", nameof(reason));
            }
            Dictionary<string, string> payload = ContentFlaggingComment(comment);
            payload.Add("reason", reason);
            return SendRequestAsync(HttpMethod.Post, route, payload, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyDictionary<string, PropertyField>> GetContentFlaggingFieldsAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyDictionary<string, PropertyField>>(HttpMethod.Get, Routes.ContentFlagging + "/fields",
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<PropertyValue>> GetFlaggedPostFieldValuesAsync(string postId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<IReadOnlyList<PropertyValue>>(HttpMethod.Get, FlaggedPostRoute(postId) + "/field_values",
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<FlaggedPost> GetFlaggedPostAsync(string postId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<FlaggedPost>(HttpMethod.Get, FlaggedPostRoute(postId), cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<User>> SearchContentReviewersAsync(string teamId, string? term = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.ContentFlagging + "/team/" + EscapeReadIdentifier(teamId, nameof(teamId)) + "/reviewers/search";
            if (!string.IsNullOrWhiteSpace(term))
            {
                route += "?term=" + Uri.EscapeDataString(term!.Trim());
            }
            return SendRequestAsync<IReadOnlyList<User>>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task AssignFlaggedPostReviewerAsync(string postId, string reviewerId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = FlaggedPostRoute(postId) + "/assign/" + EscapeReadIdentifier(reviewerId, nameof(reviewerId));
            return SendRequestAsync(HttpMethod.Post, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task KeepFlaggedPostAsync(string postId, string? comment = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Put, FlaggedPostRoute(postId) + "/keep", ContentFlaggingComment(comment), cancellationToken);
        }

        /// <inheritdoc />
        public Task RemoveFlaggedPostAsync(string postId, string? comment = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Put, FlaggedPostRoute(postId) + "/remove", ContentFlaggingComment(comment), cancellationToken);
        }

        /// <inheritdoc />
        public Task<byte[]> DownloadFlaggedPostReportAsync(string postId, string? comment = null, FlaggedPostReviewAction? plannedAction = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = FlaggedPostRoute(postId) + "/report";
            string? action = plannedAction switch
            {
                null => null,
                FlaggedPostReviewAction.Keep => "keep",
                FlaggedPostReviewAction.Remove => "remove",
                _ => throw new ArgumentOutOfRangeException(nameof(plannedAction))
            };
            Dictionary<string, string> payload = ContentFlaggingComment(comment);
            if (action is object)
            {
                payload.Add("action", action);
            }
            return DownloadContentFlaggingReportAsync(route, payload.Count == 0 ? null : payload, cancellationToken);
        }

        /// <inheritdoc />
        public Task<byte[]> DownloadFlaggedPostExposureReportAsync(string postId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return DownloadContentFlaggingReportAsync(FlaggedPostRoute(postId) + "/exposure_report", null, cancellationToken);
        }

        private static string FlaggedPostRoute(string postId)
        {
            return Routes.ContentFlagging + "/post/" + EscapeReadIdentifier(postId, nameof(postId));
        }

        private static Dictionary<string, string> ContentFlaggingComment(string? comment)
        {
            Dictionary<string, string> payload = new Dictionary<string, string>();
            if (comment is object)
            {
                payload.Add("comment", comment);
            }
            return payload;
        }

        private async Task<byte[]> DownloadContentFlaggingReportAsync(string route, object? payload, CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, route, payload,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw CreateRequestException(response, json, HttpMethod.Post, route);
            }
            return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
        }
    }
}
