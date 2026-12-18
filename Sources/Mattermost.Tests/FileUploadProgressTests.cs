using Mattermost.Models;
using System.Net;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class FileUploadProgressTests
    {
        private const string UploadedFile = """{"file_infos":[{"id":"uploaded"}]}""";

        [TestCase(50)]
        [TestCase(100)]
        public async Task ThrowingProgressHandlerDoesNotChangeUploadResult(int failAt)
        {
            var progress = new List<int>();
            int uploads = 0;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                uploads++;
                await ReadFileAsync(request, progress, true, token);
                return ApiTestHttp.Json(HttpStatusCode.OK, UploadedFile);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using MemoryStream stream = new MemoryStream([2, 3, 4, 5]);

            FileDetails file = await client.UploadFileAsync("channel", "data.bin", stream, percent =>
            {
                progress.Add(percent);
                if (percent == failAt)
                {
                    throw new InvalidOperationException("Progress handler failed.");
                }
            });

            Assert.That(progress, Is.EqualTo(new[] { 50, 100 }));
            Assert.That(file.Id, Is.EqualTo("uploaded"));
            Assert.That(uploads, Is.EqualTo(1));
        }

        [Test]
        public async Task ThrowingProgressHandlerDoesNotHideServerRejection()
        {
            var progress = new List<int>();
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                await ReadFileAsync(request, progress, true, token);
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using MemoryStream stream = new MemoryStream([2, 3, 4, 5]);

            HttpRequestException? error = await Assert.ThrowsAsync<HttpRequestException>(() =>
                client.UploadFileAsync("channel", "data.bin", stream, percent =>
                {
                    progress.Add(percent);
                    throw new InvalidOperationException("Progress handler failed.");
                }));

            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(progress, Is.EqualTo(new[] { 50 }));
        }

        [Test]
        public async Task ForwardDownloadReportsProgressForRemainingBytes([Values] bool knownLength)
        {
            var progress = new List<int>();
            using NonSeekableReadStream source = new NonSeekableReadStream([0, 1, 2, 3, 4, 5]);
            using HttpResponseMessage download = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StreamContent(source)
            };
            if (knownLength)
            {
                download.Content.Headers.ContentLength = 6;
            }
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    return download;
                }
                await ReadFileAsync(request, progress, knownLength, token);
                return ApiTestHttp.Json(HttpStatusCode.OK, UploadedFile);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using Stream stream = await client.GetFileStreamAsync("source");
            Assert.That(stream.CanSeek, Is.False);
            Assert.That(stream.ReadByte(), Is.Zero);
            Assert.That(await stream.ReadAsync(new byte[1]), Is.EqualTo(1));

            FileDetails file = await client.UploadFileAsync("channel", "data.bin", stream, progress.Add);

            Assert.That(file.Id, Is.EqualTo("uploaded"));
            Assert.That(source.CanRead, Is.False);
            Assert.That(progress, Is.EqualTo(knownLength ? new[] { 50, 100 } : new[] { 100 }));
        }

        [Test]
        public async Task SeekableStreamReportsProgressFromItsInitialPosition()
        {
            var progress = new List<int>();
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                await ReadFileAsync(request, progress, true, token);
                return ApiTestHttp.Json(HttpStatusCode.OK, UploadedFile);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using MemoryStream stream = new MemoryStream([0, 1, 2, 3, 4, 5]) { Position = 2 };

            await client.UploadFileAsync("channel", "data.bin", stream, progress.Add);

            Assert.That(progress, Is.EqualTo(new[] { 50, 100 }));
        }

        [Test]
        public async Task ForwardLargeDownloadPreservesMultipartPayload([Values] bool trackProgress)
        {
            byte[] data = new byte[1024 * 1024];
            new Random(42).NextBytes(data);
            var progress = new List<int>();
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                if (request.Method == HttpMethod.Get)
                {
                    StreamContent content = new StreamContent(new NonSeekableReadStream(data));
                    content.Headers.ContentLength = data.Length;
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
                }
                using MemoryStream multipart = new MemoryStream();
                await request.Content!.CopyToAsync(multipart, token);
                Assert.That(multipart.ToArray().AsSpan().IndexOf(data), Is.GreaterThan(0));
                Assert.That(progress, Does.Not.Contain(100));
                return ApiTestHttp.Json(HttpStatusCode.OK, UploadedFile);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using Stream stream = await client.GetFileStreamAsync("source");

            await client.UploadFileAsync("channel", "data.bin", stream, trackProgress ? progress.Add : null);

            if (trackProgress)
            {
                Assert.That(progress, Has.Count.GreaterThan(1));
                Assert.That(progress, Is.Ordered.And.Unique);
                Assert.That(progress[^1], Is.EqualTo(100));
            }
            else
            {
                Assert.That(progress, Is.Empty);
            }
        }

        [Test]
        public async Task RejectedUploadDoesNotReportCompletion([Values] bool seekable)
        {
            var progress = new List<int>();
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                await request.Content!.CopyToAsync(Stream.Null, token);
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            using Stream stream = seekable ? new MemoryStream([1, 2]) : new NonSeekableReadStream([1, 2]);

            await Assert.ThrowsAsync<HttpRequestException>(() => client.UploadFileAsync("channel", "data.bin", stream, progress.Add));
            Assert.That(progress, Does.Not.Contain(100));
        }

        private static async Task ReadFileAsync(HttpRequestMessage request, List<int> progress, bool knownLength, CancellationToken token)
        {
            HttpContent file = ((MultipartFormDataContent)request.Content!).Single();
            using Stream stream = await file.ReadAsStreamAsync(token);
            byte[] buffer = new byte[4];
            await stream.ReadExactlyAsync(buffer.AsMemory(0, 2), token);
            Assert.That(progress, Is.EqualTo(knownLength ? new[] { 50 } : Array.Empty<int>()));
            await stream.ReadExactlyAsync(buffer.AsMemory(2), token);
            Assert.That(buffer, Is.EqualTo(new byte[] { 2, 3, 4, 5 }));
            Assert.That(progress, Does.Not.Contain(100));
        }
    }
}
