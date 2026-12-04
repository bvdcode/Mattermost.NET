using Mattermost.Models.Dialogs;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class DialogInteractionTests
    {
        [TestCase("submit")]
        [TestCase("lookup")]
        public async Task SendsDialogFieldsWithoutIdentityAsync(string operation)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/actions/dialogs/" + operation));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement json = body.RootElement;
                Assert.Multiple(() =>
                {
                    Assert.That(json.GetProperty("type").GetString(), Is.EqualTo("refresh"));
                    Assert.That(json.GetProperty("url").GetString(), Is.EqualTo("/plugins/example/dialog"));
                    Assert.That(json.GetProperty("channel_id").GetString(), Is.EqualTo("channel-1"));
                    Assert.That(json.GetProperty("callback_id").GetString(), Is.EqualTo("callback"));
                    Assert.That(json.GetProperty("state").GetString(), Is.EqualTo("dialog-state"));
                    Assert.That(json.GetProperty("submission").GetProperty("selected_field").GetString(), Is.EqualTo("project"));
                    Assert.That(json.GetProperty("submission").GetProperty("query").GetString(), Is.EqualTo(" alpha "));
                    Assert.That(json.GetProperty("file_ids")[0].GetString(), Is.EqualTo("upload"));
                    Assert.That(json.GetProperty("cancelled").GetBoolean(), Is.True);
                    Assert.That(json.TryGetProperty("user_id", out _), Is.False);
                    Assert.That(json.TryGetProperty("team_id", out _), Is.False);
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, operation == "submit"
                    ? """{"type":"form","form":{"title":"Project"},"errors":{"project":"Required"}}"""
                    : """{"items":[{"text":"Project A","value":"project-a"}]}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            InteractiveDialogSubmissionRequest payload = new InteractiveDialogSubmissionRequest
            {
                Type = "refresh",
                Url = " /plugins/example/dialog ",
                ChannelId = " channel-1 ",
                UserId = "not-sent",
                TeamId = "not-sent",
                CallbackId = "callback",
                State = "dialog-state",
                FileIds = ["upload"],
                Cancelled = true,
                Submission = new Dictionary<string, JsonElement>
                {
                    ["selected_field"] = JsonSerializer.SerializeToElement("project"),
                    ["query"] = JsonSerializer.SerializeToElement(" alpha ")
                }
            };
            if (operation == "submit")
            {
                InteractiveDialogResponse response = await client.SubmitInteractiveDialogAsync(payload);
                Assert.Multiple(() =>
                {
                    Assert.That(response.Type, Is.EqualTo("form"));
                    Assert.That(response.Form!.Title, Is.EqualTo("Project"));
                    Assert.That(response.Errors!["project"], Is.EqualTo("Required"));
                });
            }
            else
            {
                InteractiveDialogLookupResponse response = await client.LookupInteractiveDialogAsync(payload);
                Assert.That(response.Items.Single().Value, Is.EqualTo("project-a"));
            }
            Assert.That(payload.UserId, Is.EqualTo("not-sent"));
        }

        [Test]
        public async Task LookupReturnsEmptyOptionsForNativeNullListAsync()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """{"items":null}""")));
            using MattermostClient client = ApiTestHttp.Client(http);
            InteractiveDialogLookupResponse response = await client.LookupInteractiveDialogAsync(
                new InteractiveDialogSubmissionRequest { Url = "/plugins/example/lookup", ChannelId = "channel-1" });
            Assert.That(response.Items, Is.Empty);
        }

        [Test]
        public async Task ExecutesDialogActionAndReadsTriggerAsync()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/actions/dialogs/execute"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.Multiple(() =>
                {
                    Assert.That(body.RootElement.GetProperty("url").GetString(), Is.EqualTo("/plugins/example/action"));
                    Assert.That(body.RootElement.GetProperty("channel_id").GetString(), Is.EqualTo("channel-1"));
                    Assert.That(body.RootElement.GetProperty("context").GetProperty("project").GetString(), Is.EqualTo("alpha"));
                    Assert.That(body.RootElement.TryGetProperty("team_id", out _), Is.False);
                });
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"trigger_id":"trigger-1"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            string trigger = await client.ExecuteInteractiveDialogActionAsync("/plugins/example/action", "channel-1",
                new Dictionary<string, string> { ["project"] = "alpha" });
            Assert.That(trigger, Is.EqualTo("trigger-1"));
        }
    }
}
