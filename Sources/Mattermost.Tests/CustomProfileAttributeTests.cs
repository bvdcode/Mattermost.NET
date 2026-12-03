using Mattermost.Models.PropertySystem;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class CustomProfileAttributeTests
    {
        private const string Root = "/chat/api/v4/custom_profile_attributes";
        private const string UserPath = "/chat/api/v4/users/user%2F1/custom_profile_attributes";
        private const string Field = "{\"id\":\"field/1\",\"name\":\"department\",\"type\":\"select\",\"target_type\":\"system\","
            + "\"attrs\":{\"visibility\":\"when_set\",\"sort_order\":10.5,\"options\":[{\"id\":\"option-1\",\"name\":\"Support\"}]}}";
        private const string Values = "{\"field/1\":\"option-1\",\"field/2\":null,\"field/3\":[\"option-1\"]}";

        [Test]
        public async Task ReadFieldsAndGroup_UsesNativePathsAndModels()
        {
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Root + "/fields").Or.EqualTo(Root + "/group"));
                string response = request.RequestUri.AbsolutePath.EndsWith("/group", StringComparison.Ordinal)
                    ? "{\"id\":\"group-1\"}" : "[" + Field + "]";
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, response));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PropertyField field = (await client.GetCustomProfileAttributeFieldsAsync()).Single();
            Assert.That(field.Attributes!["sort_order"].GetDouble(), Is.EqualTo(10.5));
            Assert.That(field.Attributes["options"][0].GetProperty("name").GetString(), Is.EqualTo("Support"));
            Assert.That(await client.GetCustomProfileAttributeGroupIdAsync(), Is.EqualTo("group-1"));
        }

        [TestCase("POST", "")]
        [TestCase("PATCH", "/field%2F1")]
        [TestCase("DELETE", "/field%2F1")]
        public async Task FieldWrites_UseProfileRouteAndOmitServerFields(string method, string suffix)
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Root + "/fields" + suffix));
                if (method == "DELETE")
                {
                    Assert.That(request.Content, Is.Null);
                    return ApiTestHttp.Json(HttpStatusCode.OK, "{\"status\":\"OK\"}");
                }
                using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                if (method == "POST")
                {
                    Assert.That(body.RootElement.EnumerateObject().Select(property => property.Name),
                        Is.EquivalentTo(new[] { "name", "type", "attrs" }));
                }
                else
                {
                    Assert.That(body.RootElement.EnumerateObject().Count(), Is.EqualTo(1));
                    Assert.That(body.RootElement.GetProperty("name").GetString(), Is.EqualTo("department"));
                }
                return ApiTestHttp.Json(method == "POST" ? HttpStatusCode.Created : HttpStatusCode.OK, Field);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            switch (method)
            {
                case "POST":
                    Assert.That((await client.CreateCustomProfileAttributeFieldAsync(JsonSerializer.Deserialize<PropertyField>(Field)!)).Id, Is.EqualTo("field/1"));
                    break;
                case "PATCH":
                    Assert.That((await client.PatchCustomProfileAttributeFieldAsync("field/1", new PropertyFieldPatch { Name = "department" })).Id, Is.EqualTo("field/1"));
                    break;
                case "DELETE": await client.DeleteCustomProfileAttributeFieldAsync("field/1"); break;
                default: throw new ArgumentOutOfRangeException(nameof(method));
            }
        }

        [TestCase("GET", UserPath)]
        [TestCase("PATCH", UserPath)]
        [TestCase("PATCH", Root + "/values")]
        public async Task ReadAndPatchValues_KeepNativeFieldMap(string method, string route)
        {
            Dictionary<string, JsonElement> input = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Values)!;
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method.Method, Is.EqualTo(method));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(route));
                if (method == "PATCH")
                {
                    using JsonDocument body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                    Assert.That(body.RootElement.GetProperty("field/1").GetString(), Is.EqualTo("option-1"));
                    Assert.That(body.RootElement.GetProperty("field/2").ValueKind, Is.EqualTo(JsonValueKind.Null));
                    Assert.That(body.RootElement.GetProperty("field/3")[0].GetString(), Is.EqualTo("option-1"));
                }
                else { Assert.That(request.Content, Is.Null); }
                return ApiTestHttp.Json(HttpStatusCode.OK, Values);
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IDictionary<string, JsonElement> result = method == "GET" ? await client.GetUserCustomProfileAttributesAsync(" user/1 ")
                : route == UserPath ? await client.PatchUserCustomProfileAttributesAsync(" user/1 ", input)
                : await client.PatchMyCustomProfileAttributesAsync(input);
            Assert.That(result["field/2"].ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(result["field/3"][0].GetString(), Is.EqualTo("option-1"));
        }
    }
}
