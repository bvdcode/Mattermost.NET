using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>The server's visual representation of a conjunction of CEL conditions.</summary>
    public class AccessControlVisualExpression
    {
        /// <summary>Conditions combined with logical AND.</summary>
        [JsonPropertyName("conditions")]
        public IReadOnlyList<AccessControlVisualCondition>? Conditions { get; set; }
    }
}
