using Mattermost.Constants;
using Mattermost.Models.AccessControl;
using Mattermost.Models.Responses;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private const string AccessControlAttributesRoute = "/access_control/attributes";

        /// <inheritdoc />
        public Task<AccessControlPolicy> SaveAccessControlPolicyAsync(AccessControlPolicy policy, string? teamId = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (policy is null)
            {
                throw new ArgumentNullException(nameof(policy));
            }
            ThrowIfWhiteSpace(policy.Type, nameof(policy.Type));
            string route = AppendAccessControlQuery(Routes.AccessControlPolicies, "team_id", teamId);
            return SendRequestAsync<AccessControlPolicy>(HttpMethod.Put, route, CreateAccessControlPolicyPayload(policy),
                cancellationToken);
        }

        /// <inheritdoc />
        public Task<AccessControlPolicy> GetAccessControlPolicyAsync(string policyId, string? channelId = null, string? teamId = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = AppendAccessControlQuery(AccessControlPolicyRoute(policyId), "channelId", channelId);
            route = AppendAccessControlQuery(route, "team_id", teamId);
            return SendRequestAsync<AccessControlPolicy>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteAccessControlPolicyAsync(string policyId, string? teamId = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = AppendAccessControlQuery(AccessControlPolicyRoute(policyId), "team_id", teamId);
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<AccessControlPolicyPage> SearchAccessControlPoliciesAsync(AccessControlPolicySearch search,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (search is null)
            {
                throw new ArgumentNullException(nameof(search));
            }
            if (search.Limit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(search.Limit));
            }
            return SendRequestAsync<AccessControlPolicyPage>(HttpMethod.Post, Routes.AccessControlPolicies + "/search",
                new
                {
                    term = search.Term,
                    type = search.Type,
                    parent_id = search.ParentId,
                    ids = CopyAccessControlValues(search.PolicyIds, nameof(search.PolicyIds)),
                    cursor = string.IsNullOrWhiteSpace(search.After) ? null : new { id = search.After!.Trim() },
                    limit = search.Limit,
                    include_children = search.IncludeChildren,
                    active = search.Active,
                    auto_add = search.AutoAdd,
                    team_id = search.TeamId,
                    scope = search.Scope,
                    scope_id = search.ScopeId,
                    actions = CopyAccessControlValues(search.Actions, nameof(search.Actions))
                }, cancellationToken);
        }

        /// <inheritdoc />
        public Task AssignAccessControlPolicyAsync(string policyId, IReadOnlyCollection<string>? channelIds = null,
            IReadOnlyCollection<string>? teamIds = null, string? adminTeamId = null, CancellationToken cancellationToken = default)
        {
            return ChangeAccessControlAssignmentAsync(HttpMethod.Post, policyId, "/assign", channelIds, teamIds, adminTeamId, cancellationToken);
        }

        /// <inheritdoc />
        public Task UnassignAccessControlPolicyAsync(string policyId, IReadOnlyCollection<string>? channelIds = null,
            IReadOnlyCollection<string>? teamIds = null, string? adminTeamId = null, CancellationToken cancellationToken = default)
        {
            return ChangeAccessControlAssignmentAsync(HttpMethod.Delete, policyId, "/unassign", channelIds, teamIds, adminTeamId, cancellationToken);
        }

        /// <inheritdoc />
        public Task SetAccessControlPolicyAutoAddAsync(string policyId, bool enabled, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = AccessControlPolicyRoute(policyId) + "/activate?active=" + (enabled ? "true" : "false");
            return SendRequestAsync(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<AccessControlPolicy>> SetAccessControlPoliciesAutoAddAsync(IReadOnlyDictionary<string, bool> updates,
            string? teamId = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (updates is null)
            {
                throw new ArgumentNullException(nameof(updates));
            }
            if (updates.Count == 0)
            {
                throw new ArgumentException("At least one policy update is required.", nameof(updates));
            }
            List<object> entries = new List<object>(updates.Count);
            foreach (KeyValuePair<string, bool> update in updates)
            {
                ThrowIfWhiteSpace(update.Key, nameof(updates));
                entries.Add(new { id = update.Key.Trim(), active = update.Value });
            }
            return SendRequestAsync<IReadOnlyList<AccessControlPolicy>>(HttpMethod.Put, Routes.AccessControlPolicies + "/activate",
                new { entries, team_id = teamId?.Trim() }, cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelListResponse> GetAccessControlPolicyChannelsAsync(string policyId, int limit = 60, string? after = null,
            string? adminTeamId = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (limit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit));
            }
            string route = AccessControlPolicyRoute(policyId) + "/resources/channels?limit=" + limit.ToString(CultureInfo.InvariantCulture);
            route = AppendAccessControlQuery(route, "after", after);
            route = AppendAccessControlQuery(route, "team_id", adminTeamId);
            return SendRequestAsync<ChannelListResponse>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelListResponse> SearchAccessControlPolicyChannelsAsync(string policyId, string? term = null,
            IReadOnlyCollection<string>? teamIds = null, bool deleted = false, bool includeDeleted = false, string? adminTeamId = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = AppendAccessControlQuery(AccessControlPolicyRoute(policyId) + "/resources/channels/search", "team_id", adminTeamId);
            return SendRequestAsync<ChannelListResponse>(HttpMethod.Post, route,
                new { term, team_ids = CopyAccessControlValues(teamIds, nameof(teamIds)), deleted, include_deleted = includeDeleted },
                cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetChannelAccessControlAttributesAsync(string channelId,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Channels + "/" + EscapeReadIdentifier(channelId, nameof(channelId)) + AccessControlAttributesRoute;
            return SendRequestAsync<IReadOnlyDictionary<string, IReadOnlyList<string>>>(HttpMethod.Get, route,
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetTeamAccessControlAttributesAsync(string teamId,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Teams + "/" + EscapeReadIdentifier(teamId, nameof(teamId)) + AccessControlAttributesRoute;
            return SendRequestAsync<IReadOnlyDictionary<string, IReadOnlyList<string>>>(HttpMethod.Get, route,
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<TeamAccessControlPolicy> GetTeamAccessControlPolicyAsync(string teamId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Teams + "/" + EscapeReadIdentifier(teamId, nameof(teamId)) + "/access_control/policy";
            return SendRequestAsync<TeamAccessControlPolicy>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<SessionAttributeManifestEntry>> GetSessionAttributesManifestAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyList<SessionAttributeManifestEntry>>(HttpMethod.Get, Routes.Users + "/sessions/attributes/manifest",
                cancellationToken: cancellationToken, requiresAuthorization: false);
        }

        private Task ChangeAccessControlAssignmentAsync(HttpMethod method, string policyId, string suffix,
            IReadOnlyCollection<string>? channelIds, IReadOnlyCollection<string>? teamIds, string? adminTeamId,
            CancellationToken cancellationToken)
        {
            CheckDisposed();
            string route = AccessControlPolicyRoute(policyId) + suffix;
            if ((channelIds is null || channelIds.Count == 0) && (teamIds is null || teamIds.Count == 0))
            {
                throw new ArgumentException("At least one channel or team is required.");
            }
            return SendRequestAsync(method, route,
                new
                {
                    channel_ids = CopyAccessControlValues(channelIds, nameof(channelIds)),
                    team_ids = CopyAccessControlValues(teamIds, nameof(teamIds)),
                    team_id = adminTeamId?.Trim()
                }, cancellationToken);
        }

        private static JsonElement CreateAccessControlPolicyPayload(AccessControlPolicy policy)
        {
            return JsonSerializer.SerializeToElement(new
            {
                id = policy.Id,
                name = policy.Name,
                type = policy.Type,
                roles = policy.Roles,
                imports = policy.Imports,
                rules = policy.Rules,
                scope = policy.Scope,
                scope_id = policy.ScopeId,
                props = policy.Properties
            });
        }

        private static string AccessControlPolicyRoute(string policyId)
        {
            return Routes.AccessControlPolicies + "/" + EscapeReadIdentifier(policyId, nameof(policyId));
        }

        private static string AppendAccessControlQuery(string route, string key, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return route;
            }
            return route + (route.IndexOf('?') < 0 ? "?" : "&") + key + "=" + Uri.EscapeDataString(value!.Trim());
        }

        private static string[]? CopyAccessControlValues(IReadOnlyCollection<string>? values, string parameterName)
        {
            if (values is null)
            {
                return null;
            }
            List<string> copy = new List<string>(values.Count);
            foreach (string value in values)
            {
                ThrowIfWhiteSpace(value, parameterName);
                copy.Add(value.Trim());
            }
            return copy.ToArray();
        }
    }
}
