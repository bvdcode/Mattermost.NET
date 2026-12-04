using Mattermost.Constants;
using Mattermost.Models.Agents;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private const string AgentBridgeTestRoute = Routes.System + "/e2e/ai_bridge";

        /// <inheritdoc />
        public Task<AgentBridgeTestState> GetAgentBridgeTestStateAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<AgentBridgeTestState>(HttpMethod.Get, AgentBridgeTestRoute, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<AgentBridgeTestState> ConfigureAgentBridgeTestAsync(AgentBridgeTestConfiguration configuration,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (configuration is null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }
            return SendRequestAsync<AgentBridgeTestState>(HttpMethod.Put, AgentBridgeTestRoute,
                JsonSerializer.SerializeToElement<AgentBridgeTestConfiguration>(configuration), cancellationToken);
        }

        /// <inheritdoc />
        public Task ResetAgentBridgeTestAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync(HttpMethod.Delete, AgentBridgeTestRoute, cancellationToken: cancellationToken);
        }
    }
}
