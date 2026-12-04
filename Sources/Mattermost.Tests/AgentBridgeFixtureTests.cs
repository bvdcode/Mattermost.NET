using Mattermost.Models.Agents;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class AgentBridgeFixtureTests
    {
        [Test]
        public async Task ConfiguresReadsAndResetsNativeBridgeFixtureAsync()
        {
            const string state = """
                {"status":{"available":true},"record_requests":true,
                 "feature_flags":{"enable_ai_plugin_bridge":true,"enable_ai_recaps":false},
                 "agent_completions":{"rewrite":[{"error":"Test failure","status_code":503}]},
                 "recorded_requests":[{"operation":"rewrite","agent_id":"agent-1","channel_id":"channel-1",
                    "messages":[{"role":"user","message":"Test message","file_ids":["file-1"]}],
                    "json_output_format":{"type":"object"}}]}
                """;
            List<HttpMethod> methods = [];
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                methods.Add(request.Method);
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/system/e2e/ai_bridge"));
                if (request.Method == HttpMethod.Put)
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    JsonElement json = body.RootElement;
                    Assert.Multiple(() =>
                    {
                        Assert.That(json.GetProperty("feature_flags").GetProperty("enable_ai_recaps").GetBoolean(), Is.False);
                        Assert.That(json.GetProperty("feature_flags").TryGetProperty("enable_ai_plugin_bridge", out _), Is.False);
                        Assert.That(json.GetProperty("agent_completions").GetProperty("rewrite")[0].GetProperty("status_code").GetInt32(), Is.EqualTo(503));
                        Assert.That(json.TryGetProperty("recorded_requests", out _), Is.False);
                    });
                }
                else
                {
                    Assert.That(request.Content, Is.Null);
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, request.Method == HttpMethod.Delete ? """{"status":"OK"}""" : state);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            AgentBridgeTestState configuration = new AgentBridgeTestState
            {
                FeatureFlags = new AgentBridgeTestFeatureFlags { EnableRecaps = false },
                AgentCompletions = new Dictionary<string, IReadOnlyList<AgentBridgeTestCompletion>>
                {
                    ["rewrite"] = [new AgentBridgeTestCompletion { Error = "Test failure", StatusCode = HttpStatusCode.ServiceUnavailable }]
                },
                RecordedRequests = [new AgentBridgeTestRequest { Operation = "do not send" }]
            };
            AgentBridgeTestState configured = await client.ConfigureAgentBridgeTestAsync(configuration);
            AgentBridgeTestState readback = await client.GetAgentBridgeTestStateAsync();
            AgentBridgeTestRequest record = readback.RecordedRequests!.Single();
            await client.ResetAgentBridgeTestAsync();
            Assert.Multiple(() =>
            {
                Assert.That(configured.Status!.Available, Is.True);
                Assert.That(configured.AgentCompletions!["rewrite"].Single().StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
                Assert.That(readback.FeatureFlags!.EnableAgentBridge, Is.True);
                Assert.That(readback.RecordRequests, Is.True);
                Assert.That(record.Operation, Is.EqualTo("rewrite"));
                Assert.That(record.Messages!.Single().Text, Is.EqualTo("Test message"));
                Assert.That(record.Messages!.Single().FileIds!.Single(), Is.EqualTo("file-1"));
                Assert.That(record.JsonOutputFormat!.Value.GetProperty("type").GetString(), Is.EqualTo("object"));
                Assert.That(methods, Is.EqualTo(new[] { HttpMethod.Put, HttpMethod.Get, HttpMethod.Delete }));
            });
        }
    }
}
