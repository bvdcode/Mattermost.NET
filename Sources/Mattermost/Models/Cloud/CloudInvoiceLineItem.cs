using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>An individual line on a Cloud invoice.</summary>
    public class CloudInvoiceLineItem
    {
        /// <summary>Price identifier.</summary>
        [JsonPropertyName("price_id")]
        public string PriceId { get; set; } = string.Empty;

        /// <summary>Native line total.</summary>
        [JsonPropertyName("total")]
        public long Total { get; set; }

        /// <summary>Quantity billed.</summary>
        [JsonPropertyName("quantity")]
        public decimal Quantity { get; set; }

        /// <summary>Native unit price.</summary>
        [JsonPropertyName("price_per_unit")]
        public long PricePerUnit { get; set; }

        /// <summary>Line description.</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>Native line type.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Additional native metadata.</summary>
        [JsonPropertyName("metadata")]
        public IReadOnlyDictionary<string, JsonElement>? Metadata { get; set; }

        /// <summary>Native billing period start.</summary>
        [JsonPropertyName("period_start")]
        public long PeriodStart { get; set; }

        /// <summary>Native billing period end.</summary>
        [JsonPropertyName("period_end")]
        public long PeriodEnd { get; set; }
    }
}
