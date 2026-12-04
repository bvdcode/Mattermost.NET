using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>An invoice for a Cloud subscription.</summary>
    public class CloudInvoice
    {
        /// <summary>Invoice identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Displayed invoice number.</summary>
        [JsonPropertyName("number")]
        public string Number { get; set; } = string.Empty;

        /// <summary>Native creation timestamp.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Native total amount.</summary>
        [JsonPropertyName("total")]
        public long Total { get; set; }

        /// <summary>Native tax amount.</summary>
        [JsonPropertyName("tax")]
        public long Tax { get; set; }

        /// <summary>Native invoice status.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>Invoice description.</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>Native timestamp at the start of the billing period.</summary>
        [JsonPropertyName("period_start")]
        public long PeriodStart { get; set; }

        /// <summary>Native timestamp at the end of the billing period.</summary>
        [JsonPropertyName("period_end")]
        public long PeriodEnd { get; set; }

        /// <summary>Related subscription identifier.</summary>
        [JsonPropertyName("subscription_id")]
        public string SubscriptionId { get; set; } = string.Empty;

        /// <summary>Invoice line items.</summary>
        [JsonPropertyName("line_items")]
        public IReadOnlyList<CloudInvoiceLineItem>? LineItems { get; set; }

        /// <summary>Current product name.</summary>
        [JsonPropertyName("current_product_name")]
        public string CurrentProductName { get; set; } = string.Empty;
    }
}
