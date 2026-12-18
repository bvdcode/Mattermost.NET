using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>A page of options in creation order, including options inherited from a template.</summary>
    public class PropertyFieldOptionPage
    {
        /// <summary>Visible choices in this page.</summary>
        [JsonPropertyName("options")]
        public IList<PropertyFieldOption> Options { get; set; } = new List<PropertyFieldOption>();

        /// <summary>Whether to continue paging, even when this page contains no visible choices.</summary>
        [JsonPropertyName("has_more")]
        public bool HasMore { get; set; }

        /// <summary>Identifier to use with the next cursor timestamp.</summary>
        [JsonPropertyName("next_cursor_id")]
        public string? NextCursorId { get; set; }

        /// <summary>Unix milliseconds to pass as the next cursor timestamp.</summary>
        [JsonPropertyName("next_cursor_create_at")]
        public long? NextCursorCreatedAt { get; set; }
    }
}
