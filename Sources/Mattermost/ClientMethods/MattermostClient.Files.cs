using Mattermost.Constants;
using Mattermost.Models;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <summary>
        /// Get file by identifier.
        /// </summary>
        /// <param name="fileId"> File identifier. </param>
        /// <returns> File bytes. </returns>
        public async Task<byte[]> GetFileAsync(string fileId)
        {
            CheckDisposed();
            string url = Routes.Files + "/" + EscapeReadIdentifier(fileId, nameof(fileId));
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Get, url).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Stream> GetFileStreamAsync(string fileId)
        {
            CheckDisposed();
            string url = Routes.Files + "/" + EscapeReadIdentifier(fileId, nameof(fileId));
            HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Get, url,
                completionOption: HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
            try
            {
                response.EnsureSuccessStatusCode();
                Stream stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                return new ResponseContentStream(stream, response, _http.Timeout);
            }
            catch
            {
                response.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Get file details by specified identifier.
        /// </summary>
        /// <param name="fileId"> File identifier. </param>
        /// <returns> File details. </returns>
        public Task<FileDetails> GetFileDetailsAsync(string fileId)
        {
            CheckDisposed();
            return SendRequestAsync<FileDetails>(HttpMethod.Get, Routes.Files + "/" + EscapeReadIdentifier(fileId, nameof(fileId)) + "/info");
        }

        /// <inheritdoc />
        public async Task<FileDetails> UploadFileAsync(string channelId, string filePath, Action<int>? progressChanged = null)
        {
            FileInfo fileInfo = new FileInfo(filePath);
            using FileStream fs = fileInfo.OpenRead();
            return await UploadFileAsync(channelId, fileInfo.Name, fs, progressChanged).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<FileDetails> UploadFileAsync(string channelId, string fileName, Stream stream, Action<int>? progressChanged = null)
        {
            CheckDisposed();
            if (stream is null) { throw new ArgumentNullException(nameof(stream)); }
            string url = Routes.Files + "?channel_id=" + Uri.EscapeDataString(channelId);
            using MultipartFormDataContent content = new MultipartFormDataContent();
            using StreamContent file = new StreamContent(UploadProgressStream.Wrap(stream, progressChanged));
            content.Add(file, "files", fileName);

            using HttpResponseMessage result = await SendHttpRequestAsync(HttpMethod.Post, url, content: content).ConfigureAwait(false);
            result.EnsureSuccessStatusCode();
            string json = await result.Content.ReadAsStringAsync().ConfigureAwait(false);
            FileResponse response = JsonSerializer.Deserialize<FileResponse>(json)
                ?? throw new JsonException("Failed to deserialize file response: " + json);
            FileDetails uploaded = response.Files.Single();
            UploadProgressStream.ReportProgress(progressChanged, 100);
            return uploaded;
        }
    }
}
