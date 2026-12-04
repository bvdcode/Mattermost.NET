using System.Collections.Generic;

namespace Mattermost.Models.AccessControl
{
    /// <summary>Filters for searching access control policies.</summary>
    public class AccessControlPolicySearch
    {
        /// <summary>Search term matched against policy names.</summary>
        public string? Term { get; set; }

        /// <summary>Native policy type.</summary>
        public string? Type { get; set; }

        /// <summary>Return policies importing this parent.</summary>
        public string? ParentId { get; set; }

        /// <summary>Restrict the search to specific policy identifiers.</summary>
        public IReadOnlyCollection<string>? PolicyIds { get; set; }

        /// <summary>Continue after this policy identifier.</summary>
        public string? After { get; set; }

        /// <summary>Maximum number of policies to return.</summary>
        public int Limit { get; set; } = 60;

        /// <summary>Whether to include child policies in the result.</summary>
        public bool IncludeChildren { get; set; }

        /// <summary>Whether to filter using the native active flag.</summary>
        public bool Active { get; set; }

        /// <summary>Filter by auto-add membership. Null leaves the setting unfiltered.</summary>
        public bool? AutoAdd { get; set; }

        /// <summary>Team context for delegated administration.</summary>
        public string? TeamId { get; set; }

        /// <summary>Native delegation scope to filter by.</summary>
        public string? Scope { get; set; }

        /// <summary>Identifier of the delegation scope.</summary>
        public string? ScopeId { get; set; }

        /// <summary>Only match policies with these actions.</summary>
        public IReadOnlyCollection<string>? Actions { get; set; }
    }
}
