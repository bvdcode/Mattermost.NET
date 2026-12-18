using Mattermost.Models.Responses.Websocket;
using Mattermost.Models.Responses.Websocket.Users;
using System;
using System.Threading;

namespace Mattermost.Events
{
    /// <summary>
    /// User status change event data.
    /// </summary>
    public class UserStatusChangeEventArgs : EventArgs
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
        /// User status update information.
        /// </summary>
        public UserStatusUpdate UserStatusUpdate { get; } = null!;

        /// <summary>
        /// Specifies whether the status change belongs to the account that received the event.
        /// </summary>
        public bool IsCurrentUser { get; }

        internal UserStatusChangeEventArgs(MattermostClient mattermostClient, WebsocketMessage response,
            CancellationToken cancellationToken, string currentUserId)
        {
            Client = mattermostClient;
            CancellationToken = cancellationToken;
            UserStatusUpdate = response.GetData<UserStatusUpdate>();
            IsCurrentUser = string.Equals(currentUserId, UserStatusUpdate.UserId, StringComparison.Ordinal);
        }
    }
}
