using Mattermost.Constants;
using Mattermost.Models.Licensing;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<ServerLicense> PreviewServerLicenseAsync(byte[] licenseFile, string fileName, CancellationToken cancellationToken = default)
        {
            return SendServerLicenseAsync(Routes.License + "/preview", licenseFile, fileName, cancellationToken);
        }

        /// <inheritdoc />
        public Task<ServerLicense> UploadServerLicenseAsync(byte[] licenseFile, string fileName, CancellationToken cancellationToken = default)
        {
            return SendServerLicenseAsync(Routes.License, licenseFile, fileName, cancellationToken);
        }

        /// <inheritdoc />
        public Task RemoveServerLicenseAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, Routes.License, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task RequestTrialLicenseAsync(int users, bool termsAccepted, bool receiveEmailsAccepted = false, TrialLicenseContact? contact = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (users <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(users), "The requested user count must be positive.");
            }
            Dictionary<string, object> body = new Dictionary<string, object>
            {
                ["users"] = users,
                ["terms_accepted"] = termsAccepted,
                ["receive_emails_accepted"] = receiveEmailsAccepted
            };
            if (contact is object)
            {
                AddTrialContactField(body, "contact_name", contact.Name);
                AddTrialContactField(body, "contact_email", contact.Email);
                AddTrialContactField(body, "company_name", contact.CompanyName);
                AddTrialContactField(body, "company_country", contact.CompanyCountry);
                AddTrialContactField(body, "company_size", contact.CompanySize);
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.TrialLicense, body, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IDictionary<string, string>> GetPreviousTrialLicenseAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<IDictionary<string, string>>(HttpMethod.Get, Routes.TrialLicense + "/prev",
                cancellationToken: cancellationToken);
        }

        private async Task<ServerLicense> SendServerLicenseAsync(string route, byte[] licenseFile, string fileName,
            CancellationToken cancellationToken)
        {
            CheckDisposed();
            if (licenseFile is null)
            {
                throw new ArgumentNullException(nameof(licenseFile));
            }
            if (licenseFile.Length == 0)
            {
                throw new ArgumentException("A license file cannot be empty.", nameof(licenseFile));
            }
            ThrowIfWhiteSpace(fileName, nameof(fileName));
            cancellationToken.ThrowIfCancellationRequested();
            using MultipartFormDataContent form = new MultipartFormDataContent();
            using ByteArrayContent file = new ByteArrayContent((byte[])licenseFile.Clone());
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, "license", fileName.Trim());
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, route, content: form,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw CreateRequestException(response, json, HttpMethod.Post, route);
            }
            ServerLicense? license = JsonSerializer.Deserialize<ServerLicense>(json);
            if (license is null || string.IsNullOrWhiteSpace(license.Id))
            {
                throw new JsonException("The server returned no license identifier.");
            }
            return license;
        }

        private static void AddTrialContactField(Dictionary<string, object> body, string key, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Trial contact details must include all company and contact fields.", "contact");
            }
            body.Add(key, value.Trim());
        }
    }
}
