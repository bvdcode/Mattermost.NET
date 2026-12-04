using Mattermost.Enums;
using Mattermost.Exceptions;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Mattermost.Tests
{
    public class ContentFlaggingReportTests
    {
        [TestCase(false, null, null, null)]
        [TestCase(false, "Reviewer note", FlaggedPostReviewAction.Keep, "keep")]
        [TestCase(false, null, FlaggedPostReviewAction.Remove, "remove")]
        [TestCase(true, null, null, null)]
        public async Task DownloadsReportThroughNativePostAsync(bool exposure, string? comment, FlaggedPostReviewAction? action,
            string? actionText)
        {
            byte[] expected = exposure ? Encoding.UTF8.GetBytes("# report metadata\nchannel,post\n") : [80, 75, 3, 4, 1, 2, 3];
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/chat/api/v4/content_flagging/post/post-1/"
                    + (exposure ? "exposure_report" : "report")));
                if (comment is null && action is null)
                {
                    Assert.That(request.Content, Is.Null);
                }
                else
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    Assert.That(body.RootElement.TryGetProperty("comment", out JsonElement note), Is.EqualTo(comment is not null));
                    if (comment is not null)
                    {
                        Assert.That(note.GetString(), Is.EqualTo(comment));
                    }
                    Assert.That(body.RootElement.GetProperty("action").GetString(), Is.EqualTo(actionText));
                }
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(expected) };
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            byte[] report = exposure
                ? await client.DownloadFlaggedPostExposureReportAsync("post-1")
                : await client.DownloadFlaggedPostReportAsync("post-1", comment, action);
            Assert.That(report, Is.EqualTo(expected));
        }

        [Test]
        public async Task PreservesServerErrorInsteadOfReturningItAsFileAsync()
        {
            const string body = """{"id":"api.data_spillage.error.user_not_reviewer","message":"Not a reviewer"}""";
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Forbidden, body)));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.DownloadFlaggedPostExposureReportAsync("post-1"));
            Assert.Multiple(() =>
            {
                Assert.That(error!.RequestMethod, Is.EqualTo("POST"));
                Assert.That(error.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
                Assert.That(error.ResponseJson, Is.EqualTo(body));
            });
        }
    }
}
