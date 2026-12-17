using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Events;
using Mattermost.Exceptions;
using Mattermost.Extensions;
using Mattermost.Models.Requests.Websocket;
using Mattermost.Models.Responses.Websocket;
using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private static readonly TimeSpan WebSocketHandshakeTimeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan WebSocketReconnectDelay = TimeSpan.FromSeconds(1);

        /// <inheritdoc />
        public async Task StartReceivingAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            await StopReceivingAsync().ConfigureAwait(false);

            CancellationTokenSource source;
            CancellationToken token;
            lock (_sessionSync)
            {
                CheckDisposed();
                cancellationToken.ThrowIfCancellationRequested();
                if (_receivingTokenSource != null)
                {
                    throw new InvalidOperationException("A WebSocket receiver has already started.");
                }
                source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, CancellationToken.None);
                token = source.Token;
                _receivingTokenSource = source;
            }
            try
            {
                await CheckAuthorizedAsync(token).ConfigureAwait(false);
                lock (_sessionSync)
                {
                    token.ThrowIfCancellationRequested();
                    ClientSession session = ActiveSession;
                    _receiverTask = Task.Run(() => ReceiveLoopAsync(session, token));
                }
            }
            catch (Exception ex)
            {
                ReleaseReceiver(source);
                Log("WebSocket startup failed", ex);
                throw;
            }
        }

        /// <inheritdoc />
        public Task StopReceivingAsync()
        {
            lock (_sessionSync)
            {
                CheckDisposed();
                return CancelReceiverAsync();
            }
        }

        private async Task CancelReceiverAsync()
        {
            if (_receivingTokenSource is null)
            {
                return;
            }
            CancellationTokenSource source = _receivingTokenSource;
            Task? receiver = _receiverTask;
            source.Cancel();
            try
            {
                if (receiver != null)
                {
                    await receiver.ConfigureAwait(false);
                }
            }
            finally
            {
                ReleaseReceiver(source);
            }
        }

        private void ReleaseReceiver(CancellationTokenSource source)
        {
            lock (_sessionSync)
            {
                if (_receivingTokenSource == source)
                {
                    source.Dispose();
                    _receivingTokenSource = null;
                    _receiverTask = null;
                }
            }
        }

        private async Task ReceiveLoopAsync(ClientSession session, CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                DisconnectionEventArgs disconnected;
                try
                {
                    using ClientWebSocket socket = new ClientWebSocket();
                    WebsocketMessage close = await ReceiveConnectionAsync(socket, session, cancellationToken).ConfigureAwait(false);
                    _isConnected = false;
                    disconnected = new DisconnectionEventArgs(close.CloseStatus, close.CloseStatusDescription, DateTime.UtcNow);
                    try
                    {
                        await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken).ConfigureAwait(false);
                    }
                    catch (WebSocketException ex)
                    {
                        Log("Could not acknowledge WebSocket close", ex);
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    disconnected = new DisconnectionEventArgs(WebSocketCloseStatus.NormalClosure, "Closed by client", DateTime.UtcNow);
                }
                catch (Exception ex)
                {
                    Log("WebSocket connection failed", ex);
                    disconnected = new DisconnectionEventArgs(null, ex.Message, DateTime.UtcNow);
                }
                finally
                {
                    _isConnected = false;
                }

                NotifyReceiver(OnDisconnected, disconnected, nameof(OnDisconnected));
                try
                {
                    await Task.Delay(WebSocketReconnectDelay, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private async Task<WebsocketMessage> ReceiveConnectionAsync(ClientWebSocket socket, ClientSession session, CancellationToken cancellationToken)
        {
            const int maxPendingEvents = 100;
            var pending = new Queue<WebsocketMessage>();
            using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, CancellationToken.None))
            {
                timeout.CancelAfter(WebSocketHandshakeTimeout);
                await socket.ConnectAsync(_websocketUri, timeout.Token).ConfigureAwait(false);
                ActionRequest request = new ActionRequest
                {
                    Seq = 1,
                    Action = WebsocketMethods.Authentication,
                    Data = new { token = session.Token }
                };
                await socket.SendAsync(request, timeout.Token).ConfigureAwait(false);
                while (true)
                {
                    WebsocketMessage reply = await socket.ReceiveAsync(timeout.Token).ConfigureAwait(false);
                    if (reply.MessageType == WebSocketMessageType.Close)
                    {
                        return reply;
                    }
                    if (reply.Seq == request.Seq)
                    {
                        if (reply.Status != MattermostStatus.Ok)
                        {
                            throw new AuthorizationException("WebSocket authentication failed.");
                        }
                        break;
                    }
                    if (pending.Count == maxPendingEvents)
                    {
                        throw new WebSocketException("Too many messages before WebSocket authentication.");
                    }
                    pending.Enqueue(reply);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            _isConnected = true;
            NotifyReceiver(OnConnected, new ConnectionEventArgs(_websocketUri, DateTime.UtcNow), nameof(OnConnected));
            while (pending.Count > 0)
            {
                HandleResponse(pending.Dequeue(), session.User.Id, cancellationToken);
            }
            while (true)
            {
                WebsocketMessage response = await socket.ReceiveAsync(cancellationToken).ConfigureAwait(false);
                if (response.MessageType == WebSocketMessageType.Close)
                {
                    return response;
                }
                HandleResponse(response, session.User.Id, cancellationToken);
            }
        }

        private void NotifyReceiver<T>(EventHandler<T>? handler, T args, string eventName)
        {
            try
            {
                handler?.Invoke(this, args);
            }
            catch (Exception ex)
            {
                Log("Error when calling " + eventName, ex);
            }
        }

        private void HandleResponse(WebsocketMessage response, string currentUserId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (OnEventReceived != null)
            {
                NotifyReceiver(OnEventReceived, new WebSocketEventArgs(this, response, cancellationToken), nameof(OnEventReceived));
                cancellationToken.ThrowIfCancellationRequested();
            }

            try
            {
                switch (response.Event)
                {
                    case MattermostEvent.Posted:
                        MessageEventArgs messageArgs = new MessageEventArgs(this, response, cancellationToken, currentUserId);
                        if (Options.ShouldDispatchMessage(messageArgs) && !cancellationToken.IsCancellationRequested)
                        {
                            OnMessageReceived?.Invoke(this, messageArgs);
                        }
                        break;

                    case MattermostEvent.StatusChange:
                        UserStatusChangeEventArgs statusArgs = new UserStatusChangeEventArgs(this, response, cancellationToken);
                        OnStatusUpdated?.Invoke(this, statusArgs);
                        break;

                    default:
                        Log($"Received event: {response.Event}");
                        break;
                }
            }
            catch (Exception ex)
            {
                Log("Error dispatching WebSocket event", ex);
            }
        }

        internal static Uri BuildWebsocketUri(Uri serverUri)
        {
            UriBuilder builder = new UriBuilder(serverUri)
            {
                Scheme = string.Equals(serverUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
                    ? "wss"
                    : "ws",
                Port = serverUri.IsDefaultPort ? -1 : serverUri.Port,
                Query = string.Empty,
                Fragment = string.Empty
            };
            return BuildRequestUri(builder.Uri, Routes.WebSocket);
        }
    }
}
