using System.Collections.Generic;

namespace Mattermost.Models.AccessControl
{
    /// <summary>Advisory action decisions for the signed-in user in a channel.</summary>
    public class AccessControlActionDecisions
    {
        internal AccessControlActionDecisions(string channelId, IReadOnlyList<string> allowedActions,
            IReadOnlyDictionary<string, AccessControlActionDecision> decisions)
        {
            ChannelId = channelId;
            AllowedActions = allowedActions;
            Decisions = decisions;
        }

        /// <summary>The evaluated channel.</summary>
        public string ChannelId { get; }

        /// <summary>Names of permitted actions. An empty list can mean all actions were denied.</summary>
        public IReadOnlyList<string> AllowedActions { get; }

        /// <summary>All evaluated actions, including denied actions, keyed by action name.</summary>
        public IReadOnlyDictionary<string, AccessControlActionDecision> Decisions { get; }
    }
}
