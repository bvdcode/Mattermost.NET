using Mattermost.Exceptions;
using Mattermost.Models.PropertySystem;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class PropertyApiTests
    {
        private const string Groups = "/chat/api/v4/properties/groups/access%2Fcontrol";
        private const string NativeField = "{\"id\":\"field/1\",\"group_id\":\"group-1\",\"name\":\"department\",\"type\":\"text\","
            + "\"target_type\":\"system\",\"object_type\":\"user\",\"create_at\":4400000000000,\"created_by\":\"admin-1\","
            + "\"permission_values\":\"admin\",\"attrs\":{\"display_name\":\"Department\",\"options_omitted\":false}}";
        private const string NativeValue = "{\"id\":\"value-1\",\"target_id\":\"user/1\",\"target_type\":\"user\",\"group_id\":\"group-1\","
            + "\"field_id\":\"field/1\",\"value\":null,\"create_at\":4400000000000,\"delete_at\":4400000000010}";

        [Test]
        public async Task GetFields_EncodesScopeAndDeltaCursorAndReadsNativeFields()
        {
            const string query = "?per_page=12&since=4400000000000&cursor_id=field%2Bcursor&cursor_update_at=4400000000010&channel_id=channel%261";
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Groups + "/user/fields" + query));
                Assert.That(request.Content, Is.Null);
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "[" + NativeField + "]"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IMattermostPropertiesClient api = client;
            PropertyField result = (await api.GetPropertyFieldsAsync(" access/control ", " user ", new PropertyFieldQuery
            {
                Since = 4400000000000, CursorId = "field+cursor", CursorTimestamp = 4400000000010,
                ChannelId = "channel&1", PerPage = 12
            })).Single();
            Assert.That(result.CreatedAt, Is.EqualTo(4400000000000));
            Assert.That(result.Attributes!["display_name"].GetString(), Is.EqualTo("Department"));
            Assert.That(result.PermissionValues, Is.EqualTo("admin"));
        }

        [Test]
        public async Task SearchFields_UsesNativePostAndNumericCursor()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Groups + "/fields/search"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.GetProperty("object_types")[1].GetString(), Is.EqualTo("post"));
                Assert.That(body.RootElement.GetProperty("cursor_create_at").GetInt64(), Is.EqualTo(4400000000000));
                Assert.That(body.RootElement.GetProperty("target_type").GetString(), Is.EqualTo("system"));
                Assert.That(body.RootElement.TryGetProperty("cursor_update_at", out _), Is.False);
                return ApiTestHttp.Json(HttpStatusCode.OK, "null");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That(await client.SearchPropertyFieldsAsync("access/control", new[] { "user", " post " }, new PropertyFieldQuery
            {
                CursorId = "cursor-1", CursorTimestamp = 4400000000000, TargetType = "system"
            }), Is.Empty);
        }

        [Test]
        public async Task CreateField_PropagatesOnlyWritableProperties()
        {
            PropertyField field = JsonSerializer.Deserialize<PropertyField>(NativeField)!;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Groups + "/user/fields"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.EnumerateObject().Select(property => property.Name), Is.EquivalentTo(
                    new[] { "name", "type", "attrs", "permission_values", "target_type" }));
                Assert.That(body.RootElement.GetProperty("attrs").GetProperty("options_omitted").GetBoolean(), Is.False);
                return ApiTestHttp.Json(HttpStatusCode.Created, NativeField);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            Assert.That((await client.CreatePropertyFieldAsync("access/control", "user", field)).Id, Is.EqualTo("field/1"));
        }

        [Test]
        public async Task PatchAndDeleteField_UseSelectedFieldRouteAndPreserveOmissions()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Groups + "/user/fields/field%2F1"));
                if (request.Method == HttpMethod.Delete)
                {
                    Assert.That(request.Content, Is.Null);
                    return ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}");
                }
                Assert.That(request.Method.Method, Is.EqualTo("PATCH"));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(1));
                Assert.That(body.RootElement.GetProperty("permission_values").GetString(), Is.EqualTo("admin"));
                return ApiTestHttp.Json(HttpStatusCode.OK, NativeField);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PropertyField field = await client.PatchPropertyFieldAsync("access/control", "user", "field/1",
                new PropertyFieldPatch { PermissionValues = "admin" });
            Assert.That(field.PermissionValues, Is.EqualTo("admin"));
            await client.DeletePropertyFieldAsync("access/control", "user", "field/1");
        }

        [TestCase(false, "/user/values/user%2F1")]
        [TestCase(true, "/system/values")]
        public async Task GetValues_SelectsNativeRouteAndReadsTombstones(bool system, string suffix)
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Groups + suffix + "?since=1"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, "[" + NativeValue + "]"));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PropertyPageOptions page = new PropertyPageOptions { Since = 1 };
            IList<PropertyValue> values = system ? await client.GetSystemPropertyValuesAsync("access/control", page)
                : await client.GetPropertyValuesAsync("access/control", "user", "user/1", page);
            Assert.That(values.Single().FieldId, Is.EqualTo("field/1"));
            Assert.That(values.Single().Value.ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(values.Single().DeletedAt, Is.EqualTo(4400000000010));
        }

        [TestCase(false, "/user/values/user%2F1")]
        [TestCase(true, "/system/values")]
        public async Task PatchValues_SendsArrayWithExplicitJsonValues(bool system, string suffix)
        {
            Dictionary<string, JsonElement> input = new Dictionary<string, JsonElement>
            {
                ["field/1"] = JsonSerializer.SerializeToElement<string?>(null),
                ["field/2"] = JsonSerializer.SerializeToElement(new[] { "red", "blue" })
            };
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo("PATCH"));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Groups + suffix));
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement[] items = body.RootElement.EnumerateArray().ToArray();
                Assert.That(items.Select(item => item.GetProperty("field_id").GetString()), Is.EqualTo(new[] { "field/1", "field/2" }));
                Assert.That(items[0].GetProperty("value").ValueKind, Is.EqualTo(JsonValueKind.Null));
                Assert.That(items[1].GetProperty("value")[1].GetString(), Is.EqualTo("blue"));
                return ApiTestHttp.Json(HttpStatusCode.OK, "[" + NativeValue + "]");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IList<PropertyValue> values = system ? await client.PatchSystemPropertyValuesAsync("access/control", input)
                : await client.PatchPropertyValuesAsync("access/control", "user", "user/1", input);
            Assert.That(values.Single().FieldId, Is.EqualTo("field/1"));
        }

        [Test]
        public async Task InvalidCursorScopeAndUndefinedValue_AreRejectedBeforeHttp()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<ArgumentException>(() => client.GetSystemPropertyValuesAsync("access_control",
                new PropertyPageOptions { CursorId = "cursor" }));
            await Assert.ThrowsAsync<ArgumentException>(() => client.SearchPropertyFieldsAsync("access_control", new[] { "user" },
                new PropertyFieldQuery { ChannelId = "channel", TargetType = "system" }));
            await Assert.ThrowsAsync<ArgumentException>(() => client.GetPropertyFieldsAsync("access_control", "user", new PropertyFieldQuery()));
            await Assert.ThrowsAsync<ArgumentException>(() => client.PatchSystemPropertyValuesAsync("access_control",
                new Dictionary<string, JsonElement> { ["field"] = default }));
        }

        [Test]
        public async Task Errors_KeepNativeStatusAndMessage()
        {
            using HttpClient http = ApiTestHttp.Create((_, _) => Task.FromResult(ApiTestHttp.Json(HttpStatusCode.NotImplemented,
                "{\"message\":\"Property API is unavailable.\"}")));
            using MattermostClient client = ApiTestHttp.Client(http);
            MattermostClientException? error = await Assert.ThrowsAsync<MattermostClientException>(() =>
                client.GetPropertyFieldsAsync("access_control", "user", new PropertyFieldQuery { TargetType = "system" }));
            Assert.That(error!.StatusCode, Is.EqualTo(HttpStatusCode.NotImplemented));
            Assert.That(error.Message, Is.EqualTo("Property API is unavailable."));
        }
    }
}
