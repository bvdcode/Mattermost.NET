using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Retention
{
    /// <summary>A page of retention policies together with the total count.</summary>
    /// <typeparam name="T">The type of policy entry.</typeparam>
    public class RetentionPolicyPage<T>
    {
        /// <summary>Policy entries in the current page.</summary>
        [JsonPropertyName("policies")]
        public IList<T> Policies { get; set; } = new List<T>();

        /// <summary>Total matching entries.</summary>
        [JsonPropertyName("total_count")]
        public long TotalCount { get; set; }
    }
}
