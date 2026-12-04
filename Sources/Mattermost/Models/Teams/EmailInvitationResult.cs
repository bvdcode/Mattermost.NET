using System.Text.Json.Serialization;

namespace Mattermost.Models.Teams
{
    /// <summary>The server's result for one recipient of a graceful email invitation.</summary>
    public class EmailInvitationResult
    {
        /// <summary>Recipient email address.</summary>
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>An invitation failure, or null if no per-recipient failure was reported.</summary>
        [JsonPropertyName("error")]
        public MattermostApiErrorDetails? Error { get; set; }
    }
}
