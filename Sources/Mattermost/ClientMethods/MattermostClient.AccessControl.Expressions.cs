using Mattermost.Constants;
using Mattermost.Models.AccessControl;
using Mattermost.Models.PropertySystem;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private const string AccessControlCelRoute = Routes.AccessControlPolicies + "/cel";

        /// <inheritdoc />
        public Task<IReadOnlyList<AccessControlExpressionIssue>> CheckAccessControlExpressionAsync(string expression, string? channelId = null,
            string? teamId = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<IReadOnlyList<AccessControlExpressionIssue>>(HttpMethod.Post, AccessControlCelRoute + "/check",
                AccessControlExpressionBody(expression, channelId, teamId), cancellationToken,
                nullResultFactory: () => Array.Empty<AccessControlExpressionIssue>());
        }

        /// <inheritdoc />
        public Task<AccessControlExpressionMatches> TestAccessControlExpressionAsync(string expression, int limit = 60, string? after = null,
            string? term = null, string? channelId = null, string? teamId = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (limit <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit));
            }
            Dictionary<string, object> body = AccessControlExpressionBody(expression, channelId, teamId);
            body.Add("limit", limit);
            if (term is object)
            {
                body.Add("term", term);
            }
            if (!string.IsNullOrWhiteSpace(after))
            {
                body.Add("after", after!.Trim());
            }
            return SendRequestAsync<AccessControlExpressionMatches>(HttpMethod.Post, AccessControlCelRoute + "/test", body, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<bool> ValidateAccessControlExpressionForCurrentUserAsync(string expression, string? channelId = null,
            string? teamId = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Post, AccessControlCelRoute + "/validate_requester",
                AccessControlExpressionBody(expression, channelId, teamId), cancellationToken).ConfigureAwait(false);
            return response.GetProperty("requester_matches").GetBoolean();
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<PropertyField>> GetAccessControlAutocompleteFieldsAsync(int limit = 60, string? after = null,
            string? channelId = null, string? teamId = null, bool includeResourceFields = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (limit < 1 || limit > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(limit));
            }
            string route = AccessControlCelRoute + "/autocomplete/fields?limit=" + limit.ToString(CultureInfo.InvariantCulture);
            route = AppendAccessControlQuery(route, "after", after);
            route = AppendAccessControlQuery(route, "channelId", channelId);
            route = AppendAccessControlQuery(route, "team_id", teamId);
            if (includeResourceFields)
            {
                route += "&include_resource_fields=true";
            }
            return SendRequestAsync<IReadOnlyList<PropertyField>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => Array.Empty<PropertyField>());
        }

        /// <inheritdoc />
        public Task<AccessControlVisualExpression> GetAccessControlVisualExpressionAsync(string expression, string? channelId = null,
            string? teamId = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<AccessControlVisualExpression>(HttpMethod.Post, AccessControlCelRoute + "/visual_ast",
                AccessControlExpressionBody(expression, channelId, teamId), cancellationToken);
        }

        /// <inheritdoc />
        public Task<AccessControlSimulationResult> SimulateAccessControlPolicyAsync(AccessControlSimulationRequest request,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (request is null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (request.Policy is null || request.Actions.Count == 0 || request.Users.Count == 0)
            {
                throw new ArgumentException("A draft policy, at least one action, and at least one user are required.", nameof(request));
            }
            return SendRequestAsync<AccessControlSimulationResult>(HttpMethod.Post, AccessControlCelRoute + "/simulate_users",
                JsonSerializer.SerializeToElement(request), cancellationToken);
        }

        /// <inheritdoc />
        public async Task<AccessControlActionDecisions> GetChannelAccessControlDecisionsAsync(string channelId,
            IReadOnlyCollection<string>? actions = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(channelId, nameof(channelId));
            if (actions is object && actions.Count > 16)
            {
                throw new ArgumentOutOfRangeException(nameof(actions), "At most sixteen actions can be evaluated.");
            }
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Post, Routes.AccessControlDecisions + "/actions/search",
                new { resource = new { id = channelId.Trim(), type = "channel" }, actions = CopyAccessControlValues(actions, nameof(actions)) },
                cancellationToken).ConfigureAwait(false);
            IReadOnlyList<string> allowed = response.GetProperty("results").EnumerateArray()
                .Select(result => result.GetProperty("action").GetProperty("name").GetString()
                    ?? throw new JsonException("A returned access control action has no name."))
                .ToArray();
            IReadOnlyDictionary<string, AccessControlActionDecision> decisions = response.GetProperty("decisions")
                .Deserialize<Dictionary<string, AccessControlActionDecision>>() ?? throw new JsonException("The access control decisions are missing.");
            string returnedChannelId = response.GetProperty("resource").GetProperty("id").GetString()
                ?? throw new JsonException("The access control resource has no channel identifier.");
            return new AccessControlActionDecisions(returnedChannelId, allowed, decisions);
        }

        private static Dictionary<string, object> AccessControlExpressionBody(string expression, string? channelId, string? teamId)
        {
            if (expression is null)
            {
                throw new ArgumentNullException(nameof(expression));
            }
            Dictionary<string, object> body = new Dictionary<string, object> { ["expression"] = expression };
            if (!string.IsNullOrWhiteSpace(channelId))
            {
                body.Add("channelId", channelId!.Trim());
            }
            if (!string.IsNullOrWhiteSpace(teamId))
            {
                body.Add("teamId", teamId!.Trim());
            }
            return body;
        }
    }
}
