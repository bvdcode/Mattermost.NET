using Mattermost.Models.Requests.Websocket;
using Mattermost.Models.Responses.Websocket;
using System;
using System.Buffers;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost.Extensions
{
    internal static class ClientWebSocketExtensions
    {
        private const int InitialBufferSize = 8192;
        private const int MaxMessageSize = 64 * 1024 * 1024;
        private static int seq = 1;

        internal static Task SendAsync<TObj>(this ClientWebSocket webSocket, TObj obj)
        {
            string json = JsonSerializer.Serialize(obj);
            byte[] data = Encoding.UTF8.GetBytes(json);

            return webSocket.SendAsync(
                new ArraySegment<byte>(data),
                WebSocketMessageType.Text,
                true,
                CancellationToken.None);
        }

        internal static async Task<WebsocketMessage> ReceiveAsync(this WebSocket webSocket, CancellationToken cancellationToken)
        {
            byte[] buffer = ArrayPool<byte>.Shared.Rent(InitialBufferSize);
            int length = 0;
            try
            {
                while (true)
                {
                    var segment = new ArraySegment<byte>(buffer, length, buffer.Length - length);
                    WebSocketReceiveResult response = await webSocket.ReceiveAsync(segment, cancellationToken).ConfigureAwait(false);
                    if (response.MessageType == WebSocketMessageType.Close)
                    {
                        WebsocketMessage close = new WebsocketMessage { MessageType = WebSocketMessageType.Close };
                        close.UpdateCloseStatusInfo(response.CloseStatus, response.CloseStatusDescription);
                        return close;
                    }

                    length += response.Count;
                    if (response.EndOfMessage)
                    {
                        WebsocketMessage message = JsonSerializer.Deserialize<WebsocketMessage>(buffer.AsSpan(0, length))
                            ?? throw new JsonException("Empty WebSocket message.");
                        message.MessageType = response.MessageType;
                        return message;
                    }
                    if (length >= MaxMessageSize)
                    {
                        webSocket.Abort();
                        throw new WebSocketException("WebSocket message exceeds the size limit.");
                    }
                    if (length == buffer.Length)
                    {
                        byte[] larger = ArrayPool<byte>.Shared.Rent(Math.Min(length * 2, MaxMessageSize));
                        Buffer.BlockCopy(buffer, 0, larger, 0, length);
                        ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
                        buffer = larger;
                    }
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
            }
        }

        internal static async Task<WebsocketMessage> RequestAsync(this ClientWebSocket webSocket, string action, object data)
        {
            const int tryCount = 100;
            ActionRequest body = new ActionRequest()
            {
                Seq = seq++,
                Action = action,
                Data = data
            };

            await webSocket.SendAsync(body).ConfigureAwait(false);

            for (int i = 0; i < tryCount; i++)
            {
                WebsocketMessage result = await webSocket.ReceiveAsync(CancellationToken.None).ConfigureAwait(false);
                if (result.Seq == body.Seq)
                {
                    return result;
                }
            }

            throw new HttpRequestException($"Request was sent but no response received with seq {body.Seq}.");
        }
    }
}
