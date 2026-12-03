using System.Text.Json.Serialization;

namespace Mattermost.Models.Saml
{
    /// <summary>Presence of the certificates and private key configured for SAML.</summary>
    public class SamlCertificateStatus
    {
        /// <summary>Whether the identity provider certificate is configured.</summary>
        [JsonPropertyName("idp_certificate_file")]
        public bool HasIdentityProviderCertificate { get; set; }

        /// <summary>Whether the service provider private key is configured.</summary>
        [JsonPropertyName("private_key_file")]
        public bool HasPrivateKey { get; set; }

        /// <summary>Whether the service provider public certificate is configured.</summary>
        [JsonPropertyName("public_certificate_file")]
        public bool HasPublicCertificate { get; set; }
    }
}
