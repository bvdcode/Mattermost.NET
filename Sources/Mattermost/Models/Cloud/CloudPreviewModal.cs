using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Content for a Cloud Preview modal.</summary>
    public class CloudPreviewModal
    {
        /// <summary>Product label.</summary>
        [JsonPropertyName("skuLabel")]
        public CloudMessageDescriptor? SkuLabel { get; set; }

        /// <summary>Modal title.</summary>
        [JsonPropertyName("title")]
        public CloudMessageDescriptor? Title { get; set; }

        /// <summary>Modal subtitle.</summary>
        [JsonPropertyName("subtitle")]
        public CloudMessageDescriptor? Subtitle { get; set; }

        /// <summary>Video URL.</summary>
        [JsonPropertyName("videoUrl")]
        public string VideoUrl { get; set; } = string.Empty;

        /// <summary>Optional video poster URL.</summary>
        [JsonPropertyName("videoPoster")]
        public string? VideoPoster { get; set; }

        /// <summary>Native use-case identifier.</summary>
        [JsonPropertyName("useCase")]
        public string UseCase { get; set; } = string.Empty;
    }
}
