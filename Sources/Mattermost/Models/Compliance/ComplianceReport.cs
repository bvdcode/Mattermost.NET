using System.Text.Json.Serialization;

namespace Mattermost.Models.Compliance
{
    /// <summary>A native Mattermost compliance report and its execution status.</summary>
    public class ComplianceReport
    {
        /// <summary>Report identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Identifier of the user who created the report.</summary>
        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Native report status.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>Number of matching entries.</summary>
        [JsonPropertyName("count")]
        public long Count { get; set; }

        /// <summary>Report description.</summary>
        [JsonPropertyName("desc")]
        public string Description { get; set; } = string.Empty;

        /// <summary>Native report type, such as adhoc or daily.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Start of the report interval in Unix milliseconds.</summary>
        [JsonPropertyName("start_at")]
        public long StartAt { get; set; }

        /// <summary>End of the report interval in Unix milliseconds.</summary>
        [JsonPropertyName("end_at")]
        public long EndAt { get; set; }

        /// <summary>Native keyword filter.</summary>
        [JsonPropertyName("keywords")]
        public string Keywords { get; set; } = string.Empty;

        /// <summary>Native email-address filter.</summary>
        [JsonPropertyName("emails")]
        public string Emails { get; set; } = string.Empty;
    }
}
