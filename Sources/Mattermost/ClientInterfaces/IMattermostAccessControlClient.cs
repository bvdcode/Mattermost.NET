using Mattermost.Models.AccessControl;
using Mattermost.Models.PropertySystem;
using Mattermost.Models.Responses;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>Attribute-based access policies, diagnostics, and server decisions.</summary>
    public interface IMattermostAccessControlClient
    {
        /// <summary>Save an access control policy. An empty ID creates an unassigned parent or permission policy.</summary>
        /// <remarks>Use the resource ID for a channel or team policy. The server determines revision and enforcement state.</remarks>
        Task<AccessControlPolicy> SaveAccessControlPolicyAsync(AccessControlPolicy policy, string? teamId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Get an access control policy. Optional channel or team context is used by delegated administrators.</summary>
        Task<AccessControlPolicy> GetAccessControlPolicyAsync(string policyId, string? channelId = null, string? teamId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Delete an access control policy.</summary>
        Task DeleteAccessControlPolicyAsync(string policyId, string? teamId = null, CancellationToken cancellationToken = default);

        /// <summary>Search accessible policies and return the page with its total count.</summary>
        Task<AccessControlPolicyPage> SearchAccessControlPoliciesAsync(AccessControlPolicySearch search,
            CancellationToken cancellationToken = default);

        /// <summary>Assign a policy to the specified channels or teams. Team targets require the team membership policy feature.</summary>
        Task AssignAccessControlPolicyAsync(string policyId, IReadOnlyCollection<string>? channelIds = null,
            IReadOnlyCollection<string>? teamIds = null, string? adminTeamId = null, CancellationToken cancellationToken = default);

        /// <summary>Unassign a policy from the specified channels or teams.</summary>
        Task UnassignAccessControlPolicyAsync(string policyId, IReadOnlyCollection<string>? channelIds = null,
            IReadOnlyCollection<string>? teamIds = null, string? adminTeamId = null, CancellationToken cancellationToken = default);

        /// <summary>Set whether one policy automatically adds matching members, via the legacy activation route.</summary>
        /// <remarks>Requires header-based authentication. This does not turn policy enforcement on or off.</remarks>
        Task SetAccessControlPolicyAutoAddAsync(string policyId, bool enabled, CancellationToken cancellationToken = default);

        /// <summary>Set automatic membership for multiple policies, keyed by policy ID. This does not change enforcement.</summary>
        Task<IReadOnlyList<AccessControlPolicy>> SetAccessControlPoliciesAutoAddAsync(IReadOnlyDictionary<string, bool> updates,
            string? teamId = null, CancellationToken cancellationToken = default);

        /// <summary>Get the channels to which a policy is assigned.</summary>
        Task<ChannelListResponse> GetAccessControlPolicyChannelsAsync(string policyId, int limit = 60, string? after = null,
            string? adminTeamId = null, CancellationToken cancellationToken = default);

        /// <summary>Search the channels assigned to a policy. The admin team ID supplies delegated permission context.</summary>
        Task<ChannelListResponse> SearchAccessControlPolicyChannelsAsync(string policyId, string? term = null,
            IReadOnlyCollection<string>? teamIds = null, bool deleted = false, bool includeDeleted = false, string? adminTeamId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Get visible access control attributes for a channel, keyed by attribute name.</summary>
        Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetChannelAccessControlAttributesAsync(string channelId,
            CancellationToken cancellationToken = default);

        /// <summary>Get visible access control attributes for a team, keyed by attribute name.</summary>
        Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> GetTeamAccessControlAttributesAsync(string teamId,
            CancellationToken cancellationToken = default);

        /// <summary>Get the team's own membership policy, enforcement state, and visible parent policies.</summary>
        Task<TeamAccessControlPolicy> GetTeamAccessControlPolicyAsync(string teamId, CancellationToken cancellationToken = default);

        /// <summary>Get session attributes the server expects the client to collect. The server infers the platform from the request.</summary>
        Task<IReadOnlyList<SessionAttributeManifestEntry>> GetSessionAttributesManifestAsync(CancellationToken cancellationToken = default);

        /// <summary>Check a CEL expression and return the diagnostics. An empty list means the syntax and types passed.</summary>
        Task<IReadOnlyList<AccessControlExpressionIssue>> CheckAccessControlExpressionAsync(string expression, string? channelId = null,
            string? teamId = null, CancellationToken cancellationToken = default);

        /// <summary>Find users matching a CEL expression in the requested context.</summary>
        Task<AccessControlExpressionMatches> TestAccessControlExpressionAsync(string expression, int limit = 60, string? after = null,
            string? term = null, string? channelId = null, string? teamId = null, CancellationToken cancellationToken = default);

        /// <summary>Check whether the signed-in user matches an access control expression.</summary>
        Task<bool> ValidateAccessControlExpressionForCurrentUserAsync(string expression, string? channelId = null,
            string? teamId = null, CancellationToken cancellationToken = default);

        /// <summary>Get fields available for autocompleting access control expressions.</summary>
        Task<IReadOnlyList<PropertyField>> GetAccessControlAutocompleteFieldsAsync(int limit = 60, string? after = null,
            string? channelId = null, string? teamId = null, bool includeResourceFields = false, CancellationToken cancellationToken = default);

        /// <summary>Convert a CEL expression to the server's visual condition representation.</summary>
        Task<AccessControlVisualExpression> GetAccessControlVisualExpressionAsync(string expression, string? channelId = null,
            string? teamId = null, CancellationToken cancellationToken = default);

        /// <summary>Simulate a draft policy for the selected users without persisting the policy or changing access.</summary>
        Task<AccessControlSimulationResult> SimulateAccessControlPolicyAsync(AccessControlSimulationRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>Get access decisions for showing actions to the signed-in user in a channel.</summary>
        /// <remarks>These decisions are advisory. Mattermost re-evaluates the policy when an action is performed.</remarks>
        Task<AccessControlActionDecisions> GetChannelAccessControlDecisionsAsync(string channelId,
            IReadOnlyCollection<string>? actions = null, CancellationToken cancellationToken = default);
    }
}
