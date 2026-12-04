using Mattermost.Constants;
using Mattermost.Models.Channels;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<BoardChannel> CreateBoardAsync(string teamId, string name, string displayName, bool isPrivate = false,
            string? header = null, string? purpose = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(teamId, nameof(teamId));
            ThrowIfWhiteSpace(name, nameof(name));
            ThrowIfWhiteSpace(displayName, nameof(displayName));
            Dictionary<string, string> body = new Dictionary<string, string>
            {
                ["team_id"] = teamId.Trim(),
                ["name"] = name.Trim(),
                ["display_name"] = displayName.Trim(),
                ["type"] = isPrivate ? "BP" : "BO"
            };
            if (header is string boardHeader)
            {
                body.Add("header", boardHeader);
            }
            if (purpose is string boardPurpose)
            {
                body.Add("purpose", boardPurpose);
            }
            return SendRequestAsync<BoardChannel>(HttpMethod.Post, Routes.Boards, body, cancellationToken);
        }
    }
}
