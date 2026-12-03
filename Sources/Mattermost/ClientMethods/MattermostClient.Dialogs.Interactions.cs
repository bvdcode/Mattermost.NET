using Mattermost.Constants;
using Mattermost.Models.Dialogs;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<InteractiveDialogResponse> SubmitInteractiveDialogAsync(InteractiveDialogSubmissionRequest request,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<InteractiveDialogResponse>(HttpMethod.Post, Routes.Dialogs + "/submit",
                CreateDialogRequestBody(request), cancellationToken);
        }

        /// <inheritdoc />
        public async Task<InteractiveDialogLookupResponse> LookupInteractiveDialogAsync(InteractiveDialogSubmissionRequest request,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            InteractiveDialogLookupResponse response = await SendRequestAsync<InteractiveDialogLookupResponse>(HttpMethod.Post,
                Routes.Dialogs + "/lookup", CreateDialogRequestBody(request), cancellationToken).ConfigureAwait(false);
            response.Items ??= new List<InteractiveDialogOption>();
            return response;
        }

        /// <inheritdoc />
        public async Task<string> ExecuteInteractiveDialogActionAsync(string url, string channelId,
            IReadOnlyDictionary<string, string>? context = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(url, nameof(url));
            ThrowIfWhiteSpace(channelId, nameof(channelId));
            Dictionary<string, object> payload = new Dictionary<string, object>
            {
                ["url"] = url.Trim(),
                ["channel_id"] = channelId.Trim()
            };
            if (context is object)
            {
                payload.Add("context", context);
            }
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Post, Routes.Dialogs + "/execute",
                JsonSerializer.SerializeToElement(payload), cancellationToken).ConfigureAwait(false);
            return response.GetProperty("trigger_id").GetString() ?? throw new JsonException("The dialog action did not return a trigger identifier.");
        }

        private static JsonElement CreateDialogRequestBody(InteractiveDialogSubmissionRequest request)
        {
            if (request is null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            ThrowIfWhiteSpace(request.Url, nameof(request.Url));
            ThrowIfWhiteSpace(request.ChannelId, nameof(request.ChannelId));
            Dictionary<string, object> payload = new Dictionary<string, object>
            {
                ["type"] = request.Type,
                ["url"] = request.Url!.Trim(),
                ["callback_id"] = request.CallbackId,
                ["state"] = request.State,
                ["channel_id"] = request.ChannelId.Trim(),
                ["submission"] = request.Submission,
                ["cancelled"] = request.Cancelled
            };
            if (request.FileIds is object)
            {
                payload.Add("file_ids", request.FileIds);
            }
            return JsonSerializer.SerializeToElement(payload);
        }
    }
}
