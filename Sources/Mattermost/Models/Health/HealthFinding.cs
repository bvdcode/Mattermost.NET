using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Health
{
    /// <summary>A finding from the server's most recent health evaluation.</summary>
    public class HealthFinding
    {
        /// <summary>Finding identifier.</summary>
        [JsonPropertyName("fingerprint")]
        public string Fingerprint { get; set; } = string.Empty;

        /// <summary>Native health rule code.</summary>
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        /// <summary>Subject of the finding.</summary>
        [JsonPropertyName("subject")]
        public string Subject { get; set; } = string.Empty;

        /// <summary>Native scope of the finding.</summary>
        [JsonPropertyName("scope")]
        public string Scope { get; set; } = string.Empty;

        /// <summary>Native severity.</summary>
        [JsonPropertyName("severity")]
        public string Severity { get; set; } = string.Empty;

        /// <summary>Current finding state.</summary>
        [JsonPropertyName("state")]
        public string State { get; set; } = string.Empty;

        /// <summary>Health dashboard area.</summary>
        [JsonPropertyName("area")]
        public string Area { get; set; } = string.Empty;

        /// <summary>Health finding surface.</summary>
        [JsonPropertyName("surface")]
        public string Surface { get; set; } = string.Empty;

        /// <summary>Localization key of the finding message.</summary>
        [JsonPropertyName("message_id")]
        public string MessageId { get; set; } = string.Empty;

        /// <summary>Rule-specific details.</summary>
        [JsonPropertyName("details")]
        public IDictionary<string, string>? Details { get; set; }

        /// <summary>Localized rule title.</summary>
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        /// <summary>Localized remediation guidance.</summary>
        [JsonPropertyName("remediation")]
        public string Remediation { get; set; } = string.Empty;

        /// <summary>Localized message.</summary>
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        /// <summary>First observation time in Unix milliseconds.</summary>
        [JsonPropertyName("first_seen_at")]
        public long FirstSeenAt { get; set; }

        /// <summary>Most recent observation time in Unix milliseconds.</summary>
        [JsonPropertyName("last_seen_at")]
        public long LastSeenAt { get; set; }

        /// <summary>Time the state began in Unix milliseconds.</summary>
        [JsonPropertyName("state_since")]
        public long StateSince { get; set; }

        /// <summary>Mute time in Unix milliseconds, or zero when unmuted.</summary>
        [JsonPropertyName("muted_at")]
        public long MutedAt { get; set; }

        /// <summary>Identifier of the user who muted the finding.</summary>
        [JsonPropertyName("muted_by")]
        public string MutedBy { get; set; } = string.Empty;
    }
}
