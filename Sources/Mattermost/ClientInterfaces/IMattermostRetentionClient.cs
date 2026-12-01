using Mattermost.Enums;
using Mattermost.Models.Retention;
using Mattermost.Models.Teams;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>Global and granular retention policies. Requires the applicable license and permissions.</summary>
    public interface IMattermostRetentionClient
    {
        /// <summary>Get the enabled deletion settings and cutoff times for the global policy.</summary>
        Task<GlobalRetentionPolicy> GetGlobalRetentionPolicyAsync(CancellationToken cancellationToken = default);

        /// <summary>Get a page of granular policies and their assignment counts.</summary>
        Task<RetentionPolicyPage<RetentionPolicy>> GetRetentionPoliciesAsync(int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default);

        /// <summary>Get the total number of granular retention policies.</summary>
        Task<long> GetRetentionPoliciesCountAsync(CancellationToken cancellationToken = default);

        /// <summary>Get a granular policy by identifier.</summary>
        Task<RetentionPolicy> GetRetentionPolicyAsync(string policyId, CancellationToken cancellationToken = default);

        /// <summary>Create a granular policy with optional team and channel assignments. A negative duration retains posts indefinitely.</summary>
        Task<RetentionPolicy> CreateRetentionPolicyAsync(string displayName, long postDurationDays, IEnumerable<string>? teamIds = null,
            IEnumerable<string>? channelIds = null, CancellationToken cancellationToken = default);

        /// <summary>Update a granular policy. Null arguments leave fields unchanged. A supplied assignment list replaces that scope's assignments, and an empty list clears them.</summary>
        Task<RetentionPolicy> PatchRetentionPolicyAsync(string policyId, string? displayName = null, long? postDurationDays = null,
            IEnumerable<string>? teamIds = null, IEnumerable<string>? channelIds = null, CancellationToken cancellationToken = default);

        /// <summary>Delete a granular retention policy.</summary>
        Task DeleteRetentionPolicyAsync(string policyId, CancellationToken cancellationToken = default);

        /// <summary>Get a page of teams assigned to the policy.</summary>
        Task<RetentionPolicyTeams> GetTeamsForRetentionPolicyAsync(string policyId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default);

        /// <summary>Search teams assigned to the policy by name or display name.</summary>
        Task<IList<Team>> SearchTeamsForRetentionPolicyAsync(string policyId, string term, CancellationToken cancellationToken = default);

        /// <summary>Add team assignments to the policy.</summary>
        Task AddTeamsToRetentionPolicyAsync(string policyId, IEnumerable<string> teamIds, CancellationToken cancellationToken = default);

        /// <summary>Remove team assignments from the policy.</summary>
        Task RemoveTeamsFromRetentionPolicyAsync(string policyId, IEnumerable<string> teamIds, CancellationToken cancellationToken = default);

        /// <summary>Get a page of channels assigned to the policy.</summary>
        Task<RetentionPolicyChannels> GetChannelsForRetentionPolicyAsync(string policyId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default);

        /// <summary>Search channels assigned to the policy. An optional type selects public or private channels.</summary>
        Task<IList<RetentionPolicyChannel>> SearchChannelsForRetentionPolicyAsync(string policyId, string term,
            IEnumerable<string>? teamIds = null, ChannelType? channelType = null, bool includeDeleted = false, bool deletedOnly = false,
            CancellationToken cancellationToken = default);

        /// <summary>Add channel assignments to the policy.</summary>
        Task AddChannelsToRetentionPolicyAsync(string policyId, IEnumerable<string> channelIds, CancellationToken cancellationToken = default);

        /// <summary>Remove channel assignments from the policy.</summary>
        Task RemoveChannelsFromRetentionPolicyAsync(string policyId, IEnumerable<string> channelIds, CancellationToken cancellationToken = default);

        /// <summary>Get the granular team policies visible to the user. Use me for the authenticated user.</summary>
        Task<RetentionPolicyPage<TeamRetentionPolicy>> GetTeamRetentionPoliciesForUserAsync(string userId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default);

        /// <summary>Get the granular channel policies visible to the user. Use me for the authenticated user.</summary>
        Task<RetentionPolicyPage<ChannelRetentionPolicy>> GetChannelRetentionPoliciesForUserAsync(string userId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default);
    }
}
