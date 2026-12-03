using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Posts
{
    /// <summary>Optional inputs for an interactive post action.</summary>
    public class PostActionRequest
    {
        /// <summary>Value selected by the user in a select action.</summary>
        [JsonPropertyName("selected_option")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? SelectedOption { get; set; }

        /// <summary>Opaque action cookie issued by Mattermost.</summary>
        [JsonPropertyName("cookie")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Cookie { get; set; }

        /// <summary>Action query values.</summary>
        [JsonPropertyName("query")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, string>? Query { get; set; }

        /// <summary>Native format that supplied the action, such as attachment or mm_block.</summary>
        [JsonPropertyName("integration_format")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? IntegrationFormat { get; set; }
    }
}
