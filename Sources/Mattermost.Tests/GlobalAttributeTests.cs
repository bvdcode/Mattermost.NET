using Mattermost.Exceptions;
using Mattermost.Models.PropertySystem;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class GlobalAttributeTests
    {
        private const string Group = "/chat/api/v4/properties/groups/access_control";
        private const string Fields = Group + "/channel/fields";
        private const string Missing = Fields + "/field%2F1/missing_values";

        [Test]
        public async Task SearchFiltersAndReadsAssignmentsAndNamingConflicts()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Group + "/attributes/search"));
                using JsonDocument json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(json.RootElement.GetProperty("term").GetString(), Is.EqualTo("Office"));
                Assert.That(json.RootElement.GetProperty("resource_type").GetString(), Is.EqualTo("user"));
                Assert.That(json.RootElement.GetProperty("source").GetString(), Is.EqualTo("ldap"));
                return ApiTestHttp.Json(HttpStatusCode.OK, """
                    {"rows":[{
                      "field":{"id":"f1","name":"Office"},"applies_to":["user","channel"],
                      "owners":[{"id":"owner","type":"plugin","scopes":["user"],"allow":["read"]}],
                      "source_kind":"external","sync_sources":["ldap"],"is_classification":true,
                      "name_conflict":{"field":{"id":"taken"},"owner_template":{"id":"parent"},"exact":true}
                    }]}
                    """);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IMattermostPropertiesClient api = client;
            GlobalAttribute row = (await api.SearchGlobalAttributesAsync(" Office ", "ldap", "user")).Rows.Single();
            Assert.That(row.Field.Id, Is.EqualTo("f1"));
            Assert.That(row.AppliesTo, Does.Contain("channel"));
            Assert.That(row.Owners!.Single().Allow, Does.Contain("read"));
            Assert.That(row.SourceKind, Is.EqualTo("external"));
            Assert.That(row.SyncSources, Does.Contain("ldap"));
            Assert.That(row.IsClassification, Is.True);
            Assert.That(row.NameConflict!.Field.Id, Is.EqualTo("taken"));
            Assert.That(row.NameConflict.OwnerTemplate!.Id, Is.EqualTo("parent"));
            Assert.That(row.NameConflict.Exact, Is.True);
        }

        [Test]
        public async Task SearchWithoutFiltersPostsAnEmptyObject()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(await request.Content!.ReadAsStringAsync(token), Is.EqualTo("{}"));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"rows":[]}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.SearchGlobalAttributesAsync()).Rows, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SummaryDistinguishesAPreviewFromAnExistingField(bool preview)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.Content, Is.Null);
                string route = preview ? Fields + "/missing_values/summary" : Missing + "/summary";
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(route));
                string id = preview ? "" : "\"field_id\":\"field/1\",";
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, $$"""
                    { {{id}} "required":true,"missing_channel_count":4400000000,"shared_channel_count":2,
                      "unique_admin_count":3,"channels_without_admin_count":4,"message_preview":"Update","notify_cooldown_ms":5600000000}
                    """));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelAttributeComplianceSummary summary = preview
                ? await client.GetNewChannelAttributeComplianceSummaryAsync()
                : await client.GetChannelAttributeComplianceSummaryAsync("field/1");
            Assert.That(summary.FieldId, Is.EqualTo(preview ? null : "field/1"));
            Assert.That(summary.Required, Is.True);
            Assert.That(summary.MissingChannelCount, Is.EqualTo(4400000000));
            Assert.That(summary.NotifyCooldownMilliseconds, Is.EqualTo(5600000000));
            Assert.That(summary.MessagePreview, Is.EqualTo("Update"));
        }

        [Test]
        public async Task MissingValuesIncludeAdministratorDetailsAndTotalCount()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Missing + "?page=3&per_page=20"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, """
                    {"total_count":4400000000,"channels":[{"channel_id":"ch","channel_name":"local","channel_display_name":"Local",
                     "channel_type":"O","team_id":"one","team_display_name":"Example","is_local":true,
                     "channel_admins":[{"id":"admin","username":"alex","first_name":"Alex","last_name":"Example","nickname":"a"}]}]}
                    """));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelsMissingAttributeValuePage page = await client.GetChannelsMissingAttributeValueAsync("field/1", 3, 20);
            Assert.That(page.TotalCount, Is.EqualTo(4400000000));
            ChannelMissingAttributeValue channel = page.Channels.Single();
            Assert.That(channel.IsLocal, Is.True);
            Assert.That(channel.TeamId, Is.EqualTo("one"));
            Assert.That(channel.ChannelAdmins.Single().Username, Is.EqualTo("alex"));
        }

        [Test]
        public async Task NotifyPostsWithoutBodyAndReadsQueueCounts()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Missing + "/notify"));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.Accepted, """
                    {"queued_admin_count":2,"queued_channel_count":9,"channels_without_admin_count":1,"truncated":true}
                    """));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            ChannelAttributeNotifyResult result = await client.NotifyChannelAdminsOfMissingAttributeAsync("field/1");
            Assert.That(result.QueuedAdminCount, Is.EqualTo(2));
            Assert.That(result.QueuedChannelCount, Is.EqualTo(9));
            Assert.That(result.ChannelsWithoutAdminCount, Is.EqualTo(1));
            Assert.That(result.Truncated, Is.True);
        }

        [Test]
        public async Task NotifyPreservesRateLimitErrors()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(
                ApiTestHttp.Json(HttpStatusCode.TooManyRequests, """{"message":"Cooldown active."}""")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.NotifyChannelAdminsOfMissingAttributeAsync("field"));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
        }

        [Test]
        public async Task RejectsInvalidIdsAndPagingAndHonorsCancellationBeforeHttp()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            CancellationToken token = new CancellationToken(true);
            await Assert.ThrowsAsync<ArgumentException>(() => client.GetChannelAttributeComplianceSummaryAsync(" "));
            await Assert.ThrowsAsync<ArgumentException>(() => client.NotifyChannelAdminsOfMissingAttributeAsync(""));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetChannelsMissingAttributeValueAsync("f", -1));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetChannelsMissingAttributeValueAsync("f", 0, 201));
            await Assert.ThrowsAsync<OperationCanceledException>(() => client.NotifyChannelAdminsOfMissingAttributeAsync("f", token));
            await Assert.ThrowsAsync<OperationCanceledException>(() => client.GetNewChannelAttributeComplianceSummaryAsync(token));
            await Assert.ThrowsAsync<OperationCanceledException>(() => client.SearchGlobalAttributesAsync(cancellationToken: token));
        }
    }
}
