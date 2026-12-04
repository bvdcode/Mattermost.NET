using System.Text.Json.Serialization;

namespace Mattermost.Models.Federation
{
    /// <summary>The receiving server's heartbeat response.</summary>
    public class RemoteClusterPing
    {
        /// <summary>Sender's timestamp in Unix milliseconds.</summary>
        [JsonPropertyName("sent_at")]
        public long SentAt { get; set; }

        /// <summary>Receiver's timestamp in Unix milliseconds.</summary>
        [JsonPropertyName("recv_at")]
        public long ReceivedAt { get; set; }
    }
}
