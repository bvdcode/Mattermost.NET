using Mattermost.Enums;
using Mattermost.Models.Retention;
using Mattermost.Models.Teams;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<RetentionPolicyTeams> GetTeamsForRetentionPolicyAsync(string policyId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return GetPagedRetentionAsync<RetentionPolicyTeams>(RetentionPolicyRoute(policyId) + "/teams", page, perPage, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<Team>> SearchTeamsForRetentionPolicyAsync(string policyId, string term, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = RetentionPolicyRoute(policyId) + "/teams/search";
            if (term is null) { throw new ArgumentNullException(nameof(term)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<Team>>(HttpMethod.Post, route, new { term = term.Trim() }, cancellationToken,
                nullResultFactory: () => new List<Team>());
        }

        /// <inheritdoc />
        public Task AddTeamsToRetentionPolicyAsync(string policyId, IEnumerable<string> teamIds, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return ChangeRetentionAssignmentsAsync(HttpMethod.Post, RetentionPolicyRoute(policyId) + "/teams", teamIds, nameof(teamIds), cancellationToken);
        }

        /// <inheritdoc />
        public Task RemoveTeamsFromRetentionPolicyAsync(string policyId, IEnumerable<string> teamIds,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return ChangeRetentionAssignmentsAsync(HttpMethod.Delete, RetentionPolicyRoute(policyId) + "/teams", teamIds, nameof(teamIds), cancellationToken);
        }

        /// <inheritdoc />
        public Task<RetentionPolicyChannels> GetChannelsForRetentionPolicyAsync(string policyId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return GetPagedRetentionAsync<RetentionPolicyChannels>(RetentionPolicyRoute(policyId) + "/channels", page, perPage, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<RetentionPolicyChannel>> SearchChannelsForRetentionPolicyAsync(string policyId, string term,
            IEnumerable<string>? teamIds = null, ChannelType? channelType = null, bool includeDeleted = false, bool deletedOnly = false,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = RetentionPolicyRoute(policyId) + "/channels/search";
            if (term is null) { throw new ArgumentNullException(nameof(term)); }
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, object> body = new Dictionary<string, object>
            {
                ["term"] = term.Trim(), ["deleted"] = deletedOnly, ["include_deleted"] = includeDeleted
            };
            if (teamIds is object) { body.Add("team_ids", CopyRetentionIds(teamIds, nameof(teamIds), cancellationToken)); }
            switch (channelType)
            {
                case null: break;
                case ChannelType.Public: body.Add("public", true); break;
                case ChannelType.Private: body.Add("private", true); break;
                default: throw new ArgumentOutOfRangeException(nameof(channelType));
            }
            return SendRequestAsync<IList<RetentionPolicyChannel>>(HttpMethod.Post, route, body, cancellationToken,
                nullResultFactory: () => new List<RetentionPolicyChannel>());
        }

        /// <inheritdoc />
        public Task AddChannelsToRetentionPolicyAsync(string policyId, IEnumerable<string> channelIds, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return ChangeRetentionAssignmentsAsync(HttpMethod.Post, RetentionPolicyRoute(policyId) + "/channels",
                channelIds, nameof(channelIds), cancellationToken);
        }

        /// <inheritdoc />
        public Task RemoveChannelsFromRetentionPolicyAsync(string policyId, IEnumerable<string> channelIds,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return ChangeRetentionAssignmentsAsync(HttpMethod.Delete, RetentionPolicyRoute(policyId) + "/channels",
                channelIds, nameof(channelIds), cancellationToken);
        }

        private Task ChangeRetentionAssignmentsAsync(HttpMethod method, string route, IEnumerable<string> ids, string parameterName,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            List<string> identifiers = CopyRetentionIds(ids, parameterName, cancellationToken);
            if (identifiers.Count == 0) { throw new ArgumentException("Specify at least one assignment identifier.", parameterName); }
            return SendRequestAsync(method, route, identifiers, cancellationToken);
        }

        private static List<string> CopyRetentionIds(IEnumerable<string> identifiers, string parameterName, CancellationToken cancellationToken)
        {
            if (identifiers is null) { throw new ArgumentNullException(parameterName); }
            List<string> result = new List<string>();
            foreach (string id in identifiers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(id)) { throw new ArgumentException("Assignment identifiers cannot be blank.", parameterName); }
                result.Add(id.Trim());
            }
            return result;
        }
    }
}
