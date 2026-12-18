using Mattermost.Builders;
using Mattermost.Models.Posts;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class PostBuilderTests
    {
        [TestCase("Message")]
        [TestCase("")]
        public async Task SendMessage_IncludesPropertiesAndAttachments(string text)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement props = body.RootElement.GetProperty("props");
                Assert.That(body.RootElement.GetProperty("message").GetString(), Is.EqualTo(text));
                Assert.That(props.GetProperty("fileId").GetString(), Is.EqualTo("clip"));
                Assert.That(props.GetProperty("attachments")[0].GetProperty("text").GetString(), Is.EqualTo("Details"));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"post-1"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PostProps properties = new PostProps
            {
                FileId = "clip",
                Attachments = { new PostPropsAttachment { Text = "Details" } }
            };

            Post post = await new PostBuilder().ToChannel("channel-1").AddText(text).AddProps(properties).SendMessageAsync(client);

            Assert.That(post.Id, Is.EqualTo("post-1"));
        }

        [Test]
        public void SendMessage_RejectsEmptyPropertiesWithoutContent()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            PostBuilder builder = new PostBuilder().ToChannel("channel-1").AddProps(new PostProps());

            Assert.Throws<ArgumentException>(() => builder.SendMessageAsync(client));
        }
    }
}
