using Mattermost.Models.Agents;
using System.Net;

namespace Mattermost.Tests
{
    public class AgentBridgeTests
    {
        [Test]
        public async Task ReadsAgentsServicesAndBridgeStatusAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.Content, Is.Null);
                string body = request.RequestUri!.PathAndQuery switch
                {
                    "/chat/api/v4/agents" =>
                        """[{"id":"agent","displayName":"Writing agent","username":"writer","service_id":"service","service_type":"local","is_default":true}]""",
                    "/chat/api/v4/llmservices" => """[{"id":"service","name":"Local service","type":"local"}]""",
                    "/chat/api/v4/agents/status" => """{"available":false,"reason":"plugin_not_found"}""",
                    _ => throw new AssertionException("Unexpected agent bridge request.")
                };
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, body));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostAgent agent = (await client.GetAgentsAsync()).Single();
            AgentService service = (await client.GetAgentServicesAsync()).Single();
            AgentBridgeStatus status = await client.GetAgentBridgeStatusAsync();
            Assert.Multiple(() =>
            {
                Assert.That(agent.Id, Is.EqualTo("agent"));
                Assert.That(agent.DisplayName, Is.EqualTo("Writing agent"));
                Assert.That(agent.Username, Is.EqualTo("writer"));
                Assert.That(agent.ServiceId, Is.EqualTo(service.Id));
                Assert.That(agent.ServiceType, Is.EqualTo(service.Type));
                Assert.That(agent.IsDefault, Is.True);
                Assert.That(service.Name, Is.EqualTo("Local service"));
                Assert.That(status.Available, Is.False);
                Assert.That(status.Reason, Is.EqualTo("plugin_not_found"));
            });
        }
    }
}
