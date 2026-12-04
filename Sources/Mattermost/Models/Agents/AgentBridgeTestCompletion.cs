using System.Net;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>One deterministic result for a test bridge operation.</summary>
    public class AgentBridgeTestCompletion
    {
        /// <summary>Successful response text. Set either this property or Error.</summary>
        [JsonPropertyName("completion")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Completion { get; set; }

        /// <summary>Simulated failure message. Set either this property or Completion.</summary>
        [JsonPropertyName("error")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Error { get; set; }

        /// <summary>Optional status code for a simulated failure.</summary>
        [JsonPropertyName("status_code")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public HttpStatusCode? StatusCode { get; set; }
    }
}
