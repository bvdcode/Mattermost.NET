using Mattermost.Constants;
using Mattermost.Models.Agents;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<IReadOnlyList<MattermostAgent>> GetAgentsAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyList<MattermostAgent>>(HttpMethod.Get, Routes.Agents,
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<AgentBridgeStatus> GetAgentBridgeStatusAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<AgentBridgeStatus>(HttpMethod.Get, Routes.Agents + "/status",
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<AgentService>> GetAgentServicesAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyList<AgentService>>(HttpMethod.Get, Routes.AgentServices,
                cancellationToken: cancellationToken);
        }
    }
}
