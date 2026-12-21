using Mattermost.Enums;
using System;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Responses.Websocket
{
    internal class WebsocketMessage
    {
        private const string EmptyData = "{}";

        public WebSocketMessageType MessageType { get; set; }
        public WebSocketCloseStatus? CloseStatus { get; private set; }
        public string? CloseStatusDescription { get; private set; }

        public void UpdateCloseStatusInfo(WebSocketCloseStatus? status, string? description)
        {
            CloseStatus = status;
            CloseStatusDescription = description;
        }

        [JsonPropertyName("status")]
        public string StatusText { get; set; } = string.Empty;

        [JsonPropertyName("event")]
        public string? EventText { get; set; }

        [JsonPropertyName("seq_reply")]
        public int Seq { get; set; }

        [JsonPropertyName("data")]
        public JsonElement? Data { get; set; }

        public MattermostEvent Event => GetEvent();

        public MattermostStatus Status => GetStatus();

        public string Json => Data is JsonElement data ? JsonSerializer.Serialize(data) : EmptyData;

        internal TObj GetData<TObj>()
        {
            return (Data is JsonElement data ? data.Deserialize<TObj>() : JsonSerializer.Deserialize<TObj>(EmptyData)) ?? default!;
        }

        private MattermostEvent GetEvent()
        {
            string eventText = (EventText ?? string.Empty)
                .Replace("_", string.Empty);
            bool parsed = Enum.TryParse<MattermostEvent>(eventText, true, out MattermostEvent result);
            return parsed ? result : MattermostEvent.Unknown;
        }

        private MattermostStatus GetStatus()
        {
            bool parsed = Enum.TryParse<MattermostStatus>(StatusText, true, out MattermostStatus result);
            return parsed ? result : MattermostStatus.Unknown;
        }
    }
}
