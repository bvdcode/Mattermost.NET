using System;

namespace Mattermost.Models.Federation
{
    /// <summary>Server-issued credentials for the receiving side of a secure connection.</summary>
    public class RemoteClusterCredentials
    {
        /// <summary>Create credentials from the identifier and token the receiving peer expects.</summary>
        public RemoteClusterCredentials(string remoteId, string token)
        {
            if (string.IsNullOrWhiteSpace(remoteId) || remoteId.IndexOfAny(new[] { '\r', '\n' }) >= 0)
            {
                throw new ArgumentException("A valid remote cluster identifier is required.", nameof(remoteId));
            }
            if (string.IsNullOrWhiteSpace(token) || token.IndexOfAny(new[] { '\r', '\n' }) >= 0)
            {
                throw new ArgumentException("A valid remote cluster token is required.", nameof(token));
            }
            RemoteId = remoteId.Trim();
            Token = token;
        }

        /// <summary>The remote identifier assigned by the receiving server.</summary>
        public string RemoteId { get; }

        internal string Token { get; }
    }
}
