using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>A diagnostic produced while checking a CEL expression.</summary>
    public class AccessControlExpressionIssue
    {
        /// <summary>Expression line reported by Mattermost.</summary>
        [JsonPropertyName("line")]
        public int Line { get; set; }

        /// <summary>Expression column reported by Mattermost.</summary>
        [JsonPropertyName("column")]
        public int Column { get; set; }

        /// <summary>Diagnostic message.</summary>
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }
}
