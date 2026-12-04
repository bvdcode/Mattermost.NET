using Mattermost.Exceptions;
using System.Net;

namespace Mattermost.Tests
{
    internal class ImageProxyTests
    {
        [TestCase("https://images.example.invalid/avatar.png?x=a&b=2", "https%3A%2F%2Fimages.example.invalid%2Favatar.png%3Fx%3Da%26b%3D2")]
        [TestCase("/static/image.png", "%2Fstatic%2Fimage.png")]
        public async Task EncodesImageUrlAsOneQueryParameterAndReturnsBytesAsync(string url, string encoded)
        {
            byte[] expected = [13, 21, 34];
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/image?url=" + encoded));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(expected) });
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.GetImageByUrlAsync(url), Is.EqualTo(expected));
        }

        [TestCase("")]
        [TestCase("file:///tmp/image.png")]
        [TestCase("data:image/png;base64,fixture")]
        [TestCase("//images.example.invalid/image.png")]
        public void RejectsUnsupportedImageAddressBeforeHttp(string url)
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.Throws<ArgumentException>(() => client.GetImageByUrlAsync(url));
        }

        [Test]
        public async Task ErrorRequestUriOmitsImageQueryAsync()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotFound,
                """{"id":"image.fixture","message":"Image not found"}""")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(
                () => client.GetImageByUrlAsync("https://images.example.invalid/private.png?key=fixture"));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(error.RequestUri, Is.EqualTo("https://mattermost.example/chat/api/v4/image"));
        }
    }
}
