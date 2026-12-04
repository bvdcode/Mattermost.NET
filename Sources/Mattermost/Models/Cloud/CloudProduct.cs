using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>A product in the Cloud catalog. Billing-only fields may be absent.</summary>
    public class CloudProduct
    {
        /// <summary>Product identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Product name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Product description, when visible.</summary>
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>Native price per seat.</summary>
        [JsonPropertyName("price_per_seat")]
        public decimal PricePerSeat { get; set; }

        /// <summary>Available add-ons, when visible.</summary>
        [JsonPropertyName("add_ons")]
        public IReadOnlyList<CloudProductAddOn>? AddOns { get; set; }

        /// <summary>Product SKU.</summary>
        [JsonPropertyName("sku")]
        public string Sku { get; set; } = string.Empty;

        /// <summary>Price identifier, when visible.</summary>
        [JsonPropertyName("price_id")]
        public string? PriceId { get; set; }

        /// <summary>Native product family, when visible.</summary>
        [JsonPropertyName("product_family")]
        public string? ProductFamily { get; set; }

        /// <summary>Native billing interval.</summary>
        [JsonPropertyName("recurring_interval")]
        public string RecurringInterval { get; set; } = string.Empty;

        /// <summary>Native billing scheme, when visible.</summary>
        [JsonPropertyName("billing_scheme")]
        public string? BillingScheme { get; set; }

        /// <summary>Native cross-sell product reference.</summary>
        [JsonPropertyName("cross_sells_to")]
        public string CrossSellsTo { get; set; } = string.Empty;
    }
}
