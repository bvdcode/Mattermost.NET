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
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private static readonly TimeSpan WebSocketHandshakeTimeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan WebSocketCloseTimeout = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan WebSocketReconnectDelay = TimeSpan.FromSeconds(1);
        private CancellationTokenSource? _receivingTokenSource;
        private Task? _receiverCompletion;
        private long _receiverVersion;

        private bool IsReceiverBusy => _receiverCompletion?.IsCompleted == false
            || (_receiverCompletion is null && _receivingTokenSource is object);

        /// <inheritdoc />
        public async Task StartReceivingAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            (long version, Task stopped) = BeginReceiverStop();
            await stopped.ConfigureAwait(false);

            CancellationTokenSource source;
            CancellationToken token;
            lock (_sessionSync)
            {
                CheckDisposed();
                cancellationToken.ThrowIfCancellationRequested();
                if (version != _receiverVersion)
                {
                    throw new OperationCanceledException("The WebSocket receiver was stopped or restarted before startup completed.");
                }
                CheckLoginNotInProgress();
                source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, CancellationToken.None);
                token = source.Token;
                _receivingTokenSource = source;
            }
            try
            {
                ClientSession authenticated = _session ?? await ReadApiKeySessionAsync(token).ConfigureAwait(false);
                lock (_sessionSync)
                {
                    token.ThrowIfCancellationRequested();
                    CheckDisposed();
                    if (_receivingTokenSource != source)
                    {
                        throw new OperationCanceledException(token);
                    }
                    ClientSession session = _session ??= authenticated;
                    _receiverCompletion = Task.Run(() => ReceiveLoopAsync(session, token));
                }
            }
            catch (Exception ex)
            {
                lock (_sessionSync)
                {
                    if (_receivingTokenSource == source)
                    {
                        _receivingTokenSource = null;
                        source.Dispose();
                    }
                }
                Log("WebSocket startup failed", ex);
                throw;
            }
        }

        /// <inheritdoc />
        public Task StopReceivingAsync() => BeginReceiverStop().Completion;

        private (long Version, Task Completion) BeginReceiverStop(ClientSession? loggedOutSession = null, bool disposing = false)
        {
            CancellationTokenSource source;
            TaskCompletionSource<bool> cancelled;
            Task stopped;
            long version;
            lock (_sessionSync)
            {
                if (loggedOutSession is object)
                {
                    if (!ReferenceEquals(_session, loggedOutSession))
                    {
                        return (_receiverVersion, Task.CompletedTask);
                    }
                    _session = null;
                }
                else if (!disposing)
                {
                    CheckDisposed();
                }
                version = ++_receiverVersion;
                if (_receivingTokenSource is null)
                {
                    return (version, _receiverCompletion ?? Task.CompletedTask);
                }

                source = _receivingTokenSource;
                _receivingTokenSource = null;
                cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                stopped = FinishReceiverStopAsync(source, cancelled.Task, _receiverCompletion);
                _receiverCompletion = stopped;
            }
            try
            {
                source.Cancel();
                cancelled.SetResult(true);
            }
            catch (AggregateException ex)
            {
                if (disposing)
                {
                    cancelled.SetResult(true);
                    throw;
                }
                cancelled.SetException(ex);
                Log("WebSocket cancellation callback failed", ex);
            }
            return (version, stopped);
        }

        private async Task FinishReceiverStopAsync(CancellationTokenSource source, Task cancelled, Task? receiver)
        {
            try
            {
                await Task.WhenAll(cancelled, receiver ?? Task.CompletedTask).ConfigureAwait(false);
            }
            finally
            {
                source.Dispose();
                lock (_sessionSync)
                {
                    _receiverCompletion = null;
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
                    disconnected = new DisconnectionEventArgs(close.CloseStatus, close.CloseStatusDescription, DateTime.UtcNow);
                    if (socket.State == WebSocketState.CloseReceived)
                    {
                        await AcknowledgeCloseAsync(socket).ConfigureAwait(false);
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

            return await ReceiveUntilClosedAsync(socket, session.User.Id, pending, cancellationToken).ConfigureAwait(false);
        }

        private async Task<WebsocketMessage> ReceiveUntilClosedAsync(ClientWebSocket socket, string userId,
            Queue<WebsocketMessage> pending, CancellationToken cancellationToken)
        {
            using CancellationTokenSource deadline = new CancellationTokenSource();
            var stopping = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using CancellationTokenRegistration registration = cancellationToken.Register(() => stopping.TrySetResult(true));
            if (!cancellationToken.IsCancellationRequested)
            {
                _isConnected = true;
                NotifyReceiver(OnConnected, new ConnectionEventArgs(_websocketUri, DateTime.UtcNow), nameof(OnConnected));
            }
            while (pending.Count > 0)
            {
                HandleResponse(pending.Dequeue(), userId, cancellationToken);
            }

            Task<WebsocketMessage> receive = ReceiveEventsAsync(socket, userId, cancellationToken, deadline.Token);
            await Task.WhenAny(receive, stopping.Task).ConfigureAwait(false);
            _isConnected = false;
            if (!receive.IsCompleted)
            {
                deadline.CancelAfter(WebSocketCloseTimeout);
                try
                {
                    Task close = socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, deadline.Token);
                    await Task.WhenAll(receive, close).ConfigureAwait(false);
                }
                catch (OperationCanceledException ex) when (deadline.IsCancellationRequested)
                {
                    throw new TimeoutException("The WebSocket close handshake timed out.", ex);
                }
            }
            return await receive.ConfigureAwait(false);
        }

        private async Task AcknowledgeCloseAsync(ClientWebSocket socket)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(WebSocketCloseTimeout);
            try
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is WebSocketException || ex is OperationCanceledException)
            {
                Log("Could not acknowledge WebSocket close", ex);
            }
        }

        private async Task<WebsocketMessage> ReceiveEventsAsync(ClientWebSocket socket, string userId,
            CancellationToken stopping, CancellationToken deadline)
        {
            while (true)
            {
                WebsocketMessage response;
                try
                {
                    response = await socket.ReceiveAsync(deadline).ConfigureAwait(false);
                }
                catch (JsonException ex)
                {
                    Log("Invalid WebSocket message", ex);
                    continue;
                }

                if (response.MessageType == WebSocketMessageType.Close)
                {
                    return response;
                }
                HandleResponse(response, userId, stopping);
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
            if (cancellationToken.IsCancellationRequested) { return; }
            if (OnEventReceived != null)
            {
                NotifyReceiver(OnEventReceived, new WebSocketEventArgs(this, response, cancellationToken), nameof(OnEventReceived));
                if (cancellationToken.IsCancellationRequested) { return; }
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
                        UserStatusChangeEventArgs statusArgs = new UserStatusChangeEventArgs(this, response, cancellationToken, currentUserId);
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
