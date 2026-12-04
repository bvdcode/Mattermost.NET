using Mattermost.Models.Cloud;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    internal class CloudBillingTests
    {
        [TestCase(false, "")]
        [TestCase(true, "?include_legacy=true")]
        public async Task ListsProductsAndRetainsNativePricesAsync(bool legacy, string query)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/products" + query));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """
                    [{"id":"p1","name":"Example","sku":"cloud-fixture","price_per_seat":1.25,
                      "add_ons":[{"id":"addon","display_name":"Add-on","price_per_seat":0.5}],"recurring_interval":"month"}]
                    """));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            CloudProduct product = (await client.GetCloudProductsAsync(legacy)).Single();
            Assert.That(product.PricePerSeat, Is.EqualTo(1.25m));
            Assert.That(product.AddOns!.Single().PricePerSeat, Is.EqualTo(0.5m));
            Assert.That(product.PriceId, Is.Null);
        }

        [Test]
        public async Task ReadsLimitsWithoutConflatingNullWithZeroAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/limits"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK,
                    """{"files":{"total_storage":9000000000},"messages":{"history":null},"teams":{"active":0}}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            CloudProductLimits limits = await client.GetCloudLimitsAsync();
            Assert.That(limits.Files!.TotalStorage, Is.EqualTo(9000000000L));
            Assert.That(limits.Messages!.History, Is.Null);
            Assert.That(limits.Teams!.Active, Is.Zero);
        }

        [TestCase("GET", "", false)]
        [TestCase("PUT", "", true)]
        [TestCase("PUT", "/address", false)]
        public async Task UsesNativeCustomerAndAddressSchemasAsync(string method, string suffix, bool updateCustomer)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/customer" + suffix));
                if (method == "PUT")
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    if (updateCustomer)
                    {
                        Assert.That(body.RootElement.GetProperty("name").GetString(), Is.EqualTo("Fixture"));
                        Assert.That(body.RootElement.GetProperty("num_employees").GetInt32(), Is.EqualTo(10));
                        Assert.That(body.RootElement.GetProperty("monthly_subscription_alt_payment_method").GetString(), Is.EqualTo("fixture"));
                        Assert.That(body.RootElement.TryGetProperty("id", out _), Is.False);
                        Assert.That(body.RootElement.TryGetProperty("billing_address", out _), Is.False);
                        Assert.That(body.RootElement.TryGetProperty("email", out _), Is.False);
                    }
                    else
                    {
                        Assert.That(body.RootElement.GetProperty("line1").GetString(), Is.EqualTo("Fixture address"));
                        Assert.That(body.RootElement.GetProperty("postal_code").GetString(), Is.EqualTo("00000"));
                        Assert.That(body.RootElement.TryGetProperty("billing_address", out _), Is.False);
                    }
                }
                return ApiTestHttp.Json(HttpStatusCode.OK, """
                    {"id":"customer","name":"Fixture","contact_first_name":"Sample",
                     "billing_address":{"line1":"Fixture address","postal_code":"00000"},
                     "payment_method":{"type":"card","last_four":"4242"}}
                    """);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            CloudCustomer customer;
            if (method == "GET")
            {
                customer = await client.GetCloudCustomerAsync();
            }
            else if (updateCustomer)
            {
                customer = await client.UpdateCloudCustomerAsync(new CloudCustomer
                {
                    Id = "not sent", Name = "Fixture", NumEmployees = 10, MonthlySubscriptionAltPaymentMethod = "fixture"
                });
            }
            else
            {
                customer = await client.UpdateCloudCustomerAddressAsync(new CloudAddress { Line1 = "Fixture address", PostalCode = "00000" });
            }
            Assert.That(customer.Id, Is.EqualTo("customer"));
            Assert.That(customer.BillingAddress!.PostalCode, Is.EqualTo("00000"));
            Assert.That(customer.PaymentMethod!.LastFour, Is.EqualTo("4242"));
        }

        [Test]
        public async Task ReadsSubscriptionStringFlagsAndNestedInvoiceAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/subscription"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """
                    {"id":"sub","is_free_trial":"true","is_cloud_preview":true,"delinquent_since":null,
                     "last_invoice":{"id":"invoice","total":3500000000},"compliance_blocked":"false"}
                    """));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            CloudSubscription result = await client.GetCloudSubscriptionAsync();
            Assert.That(result.IsFreeTrial, Is.EqualTo("true"));
            Assert.That(result.IsCloudPreview, Is.True);
            Assert.That(result.DelinquentSince, Is.Null);
            Assert.That(result.LastInvoice!.Total, Is.EqualTo(3500000000L));
        }

        [Test]
        public async Task ReadsInvoiceLineItemsAsync()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/subscription/invoices"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """
                    [{"id":"invoice","tax":5,"line_items":[{"description":"prorated","quantity":1.5,
                      "price_per_unit":500,"metadata":{"period":"partial"}}]}]
                    """));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            CloudInvoiceLineItem item = (await client.GetCloudInvoicesAsync()).Single().LineItems!.Single();
            Assert.That(item.Quantity, Is.EqualTo(1.5m));
            Assert.That(item.PricePerUnit, Is.EqualTo(500L));
            Assert.That(item.Metadata!["period"].GetString(), Is.EqualTo("partial"));
        }

        [Test]
        public async Task ReturnsInvoicePdfBytesAsync()
        {
            byte[] pdf = "%PDF-fixture"u8.ToArray();
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo("/chat/api/v4/cloud/subscription/invoices/in_123/pdf"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(pdf) });
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.DownloadCloudInvoicePdfAsync("in_123"), Is.EqualTo(pdf));
        }
    }
}
