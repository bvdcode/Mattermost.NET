using Mattermost.Constants;
using Mattermost.Models.OAuth;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<IList<OutgoingOAuthConnection>> GetOutgoingOAuthConnectionsAsync(string? teamId = null, int limit = 10,
            string? fromId = null, string? audience = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (limit < 1 || limit > 100) { throw new ArgumentOutOfRangeException(nameof(limit)); }
            string route = Routes.OutgoingOAuthConnections + "?limit=" + limit.ToString(CultureInfo.InvariantCulture);
            if (teamId is string team) { route += "&team_id=" + EscapeReadIdentifier(team, nameof(teamId)); }
            if (fromId is string cursor) { route += "&from_id=" + EscapeReadIdentifier(cursor, nameof(fromId)); }
            if (audience is string filter) { route += "&audience=" + EscapeReadIdentifier(filter, nameof(audience)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<OutgoingOAuthConnection>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<OutgoingOAuthConnection>());
        }

        /// <inheritdoc />
        public Task<OutgoingOAuthConnection> GetOutgoingOAuthConnectionAsync(string connectionId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = OutgoingOAuthConnectionRoute(connectionId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<OutgoingOAuthConnection>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<OutgoingOAuthConnection> CreateOutgoingOAuthConnectionAsync(OutgoingOAuthConnectionSettings settings,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (settings is null) { throw new ArgumentNullException(nameof(settings)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<OutgoingOAuthConnection>(HttpMethod.Post, Routes.OutgoingOAuthConnections,
                BuildOutgoingOAuthConnectionPayload(settings, null), cancellationToken);
        }

        /// <inheritdoc />
        public Task<OutgoingOAuthConnection> UpdateOutgoingOAuthConnectionAsync(string connectionId, OutgoingOAuthConnectionSettings settings,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = OutgoingOAuthConnectionRoute(connectionId);
            if (settings is null) { throw new ArgumentNullException(nameof(settings)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<OutgoingOAuthConnection>(HttpMethod.Put, route,
                BuildOutgoingOAuthConnectionPayload(settings, connectionId), cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteOutgoingOAuthConnectionAsync(string connectionId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = OutgoingOAuthConnectionRoute(connectionId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task ValidateOutgoingOAuthConnectionAsync(OutgoingOAuthConnectionSettings? settings = null, string? connectionId = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (settings is null && connectionId is null)
            {
                throw new ArgumentException("Provide connection settings or an existing connection identifier.", nameof(settings));
            }
            if (connectionId is string id && string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A connection identifier cannot be blank.", nameof(connectionId));
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.OutgoingOAuthConnections + "/validate",
                BuildOutgoingOAuthConnectionPayload(settings, connectionId), cancellationToken);
        }

        private static Dictionary<string, JsonElement> BuildOutgoingOAuthConnectionPayload(OutgoingOAuthConnectionSettings? settings,
            string? connectionId)
        {
            Dictionary<string, JsonElement> body = new Dictionary<string, JsonElement>();
            if (settings is object)
            {
                foreach (JsonProperty field in JsonSerializer.SerializeToElement(settings).EnumerateObject())
                {
                    body.Add(field.Name, field.Value);
                }
            }
            if (connectionId is string id) { body.Add("id", JsonSerializer.SerializeToElement(id.Trim())); }
            return body;
        }

        private static string OutgoingOAuthConnectionRoute(string connectionId)
        {
            return Routes.OutgoingOAuthConnections + "/" + EscapeReadIdentifier(connectionId, nameof(connectionId));
        }
    }
}
