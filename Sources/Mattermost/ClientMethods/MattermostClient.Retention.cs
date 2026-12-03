using Mattermost.Constants;
using Mattermost.Helpers;
using Mattermost.Models.Retention;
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
        private const string RetentionPoliciesRoute = Routes.DataRetention + "/policies";

        /// <inheritdoc />
        public Task<GlobalRetentionPolicy> GetGlobalRetentionPolicyAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<GlobalRetentionPolicy>(HttpMethod.Get, Routes.DataRetention + "/policy", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<RetentionPolicyPage<RetentionPolicy>> GetRetentionPoliciesAsync(int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return GetPagedRetentionAsync<RetentionPolicyPage<RetentionPolicy>>(RetentionPoliciesRoute, page, perPage, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<long> GetRetentionPoliciesCountAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            JsonElement body = await SendRequestAsync<JsonElement>(HttpMethod.Get, Routes.DataRetention + "/policies_count",
                cancellationToken: cancellationToken).ConfigureAwait(false);
            if (body.ValueKind != JsonValueKind.Object || !body.TryGetProperty("total_count", out JsonElement count) ||
                count.ValueKind != JsonValueKind.Number || !count.TryGetInt64(out long total))
            {
                throw new JsonException("The retention policy count is missing or invalid.");
            }
            return total;
        }

        /// <inheritdoc />
        public Task<RetentionPolicy> GetRetentionPolicyAsync(string policyId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = RetentionPolicyRoute(policyId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<RetentionPolicy>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<RetentionPolicy> CreateRetentionPolicyAsync(string displayName, long postDurationDays, IEnumerable<string>? teamIds = null,
            IEnumerable<string>? channelIds = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (displayName is null) { throw new ArgumentNullException(nameof(displayName)); }
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, object> body = BuildRetentionPolicyPayload(displayName, postDurationDays, teamIds, channelIds, cancellationToken);
            return SendRequestAsync<RetentionPolicy>(HttpMethod.Post, RetentionPoliciesRoute, body, cancellationToken);
        }

        /// <inheritdoc />
        public Task<RetentionPolicy> PatchRetentionPolicyAsync(string policyId, string? displayName = null, long? postDurationDays = null,
            IEnumerable<string>? teamIds = null, IEnumerable<string>? channelIds = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = RetentionPolicyRoute(policyId);
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, object> body = BuildRetentionPolicyPayload(displayName, postDurationDays, teamIds, channelIds, cancellationToken);
            return SendRequestAsync<RetentionPolicy>(new HttpMethod("PATCH"), route, body, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteRetentionPolicyAsync(string policyId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = RetentionPolicyRoute(policyId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<RetentionPolicyPage<TeamRetentionPolicy>> GetTeamRetentionPoliciesForUserAsync(string userId, int page = 0,
            int perPage = 60, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Users + "/" + EscapeReadIdentifier(userId, nameof(userId)) + "/data_retention/team_policies";
            return GetPagedRetentionAsync<RetentionPolicyPage<TeamRetentionPolicy>>(route, page, perPage, cancellationToken);
        }

        /// <inheritdoc />
        public Task<RetentionPolicyPage<ChannelRetentionPolicy>> GetChannelRetentionPoliciesForUserAsync(string userId, int page = 0,
            int perPage = 60, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Users + "/" + EscapeReadIdentifier(userId, nameof(userId)) + "/data_retention/channel_policies";
            return GetPagedRetentionAsync<RetentionPolicyPage<ChannelRetentionPolicy>>(route, page, perPage, cancellationToken);
        }

        private Task<T> GetPagedRetentionAsync<T>(string route, int page, int perPage, CancellationToken cancellationToken)
        {
            string query = QueryHelpers.BuildPagedQuery(page, perPage);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<T>(HttpMethod.Get, route + "?" + query, cancellationToken: cancellationToken);
        }

        private static Dictionary<string, object> BuildRetentionPolicyPayload(string? displayName, long? postDurationDays,
            IEnumerable<string>? teamIds, IEnumerable<string>? channelIds, CancellationToken cancellationToken)
        {
            Dictionary<string, object> body = new Dictionary<string, object>();
            if (displayName is string name)
            {
                if (string.IsNullOrWhiteSpace(name)) { throw new ArgumentException("A policy name is required.", nameof(displayName)); }
                body.Add("display_name", name.Trim());
            }
            if (postDurationDays is long days) { body.Add("post_duration", days); }
            if (teamIds is object) { body.Add("team_ids", CopyRetentionIds(teamIds, nameof(teamIds), cancellationToken)); }
            if (channelIds is object) { body.Add("channel_ids", CopyRetentionIds(channelIds, nameof(channelIds), cancellationToken)); }
            return body;
        }

        private static string RetentionPolicyRoute(string policyId)
        {
            return RetentionPoliciesRoute + "/" + EscapeReadIdentifier(policyId, nameof(policyId));
        }
    }
}
