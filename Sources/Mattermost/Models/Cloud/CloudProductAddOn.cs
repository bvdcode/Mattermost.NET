using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>An add-on offered for a Cloud product.</summary>
    public class CloudProductAddOn
    {
        /// <summary>Add-on identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Native add-on name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Add-on display name.</summary>
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Native price per seat.</summary>
        [JsonPropertyName("price_per_seat")]
        public decimal PricePerSeat { get; set; }
    }
}
