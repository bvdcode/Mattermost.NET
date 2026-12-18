using Mattermost.Enums;
using Mattermost.Models.Responses.Websocket;
using System.Threading;

namespace Mattermost.Events
{
    /// <summary>
    /// WebSocket event message data.
    /// </summary>
    public class WebSocketEventArgs
    {
        /// <summary>
        /// Mattermost client instance.
        /// </summary>
        public IMattermostClient Client { get; } = null!;

        /// <summary>
        /// Cancellation token from <see cref="IMattermostClient.StartReceivingAsync(CancellationToken)"/>
        /// </summary>
        public CancellationToken CancellationToken { get; }

        /// <summary>
        /// JSON payload from the WebSocket message's <c>data</c> field.
        /// </summary>
        public string RawUpdateJson { get; } = null!;

        /// <summary>
        /// Event type.
        /// </summary>
        public MattermostEvent Event { get; } = MattermostEvent.Unknown;

        /// <summary>
        /// Original event name sent by the server, including names not defined in
        /// <see cref="MattermostEvent"/>. Null if the message has no event name.
        /// </summary>
        public string? EventName { get; }

        internal WebSocketEventArgs(MattermostClient mattermostClient, WebsocketMessage response, CancellationToken cancellationToken)
        {
            Event = response.Event;
            EventName = response.EventText;
            Client = mattermostClient;
            RawUpdateJson = response.Json;
            CancellationToken = cancellationToken;
        }
    }
}
