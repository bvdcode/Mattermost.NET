using Mattermost.Models.PropertySystem;
using System.Net;
using System.Text.Json;

namespace Mattermost.Tests
{
    [TestFixture]
    internal class PropertyFieldOptionTests
    {
        private const string Route = "/chat/api/v4/properties/groups/group%2F1/type%2F2/fields/field%2F3/options";
        private const string Option = """
            {"id":"opt/1","name":"Blue","color":"#123456","attrs":{"code":4},"parents":["Colors"],"read_only":true,"create_at":4400000000000}
            """;

        [Test]
        public async Task EmptyPageCanContinueWithTheServerCursor()
        {
            int reads = 0;
            using HttpClient http = ApiTestHttp.Create((request, _) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
                Assert.That(request.Content, Is.Null);
                if (++reads == 1)
                {
                    Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route));
                    return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK,
                        """{"options":[],"has_more":true,"next_cursor_id":"a+b","next_cursor_create_at":4400000000000}"""));
                }
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route + "?per_page=200&cursor_id=a%2Bb&cursor_create_at=4400000000000"));
                return Task.FromResult(ApiTestHttp.Json(HttpStatusCode.OK, $$"""{"options":[{{Option}}],"has_more":false}"""));
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IMattermostPropertiesClient api = client;
            PropertyFieldOptionPage first = await api.GetPropertyFieldOptionsAsync("group/1", "type/2", "field/3");
            Assert.That(first.Options, Is.Empty);
            Assert.That(first.HasMore, Is.True);
            PropertyFieldOptionPage last = await api.GetPropertyFieldOptionsAsync("group/1", "type/2", "field/3",
                new PropertyPageOptions { CursorId = first.NextCursorId, CursorTimestamp = first.NextCursorCreatedAt, PerPage = 200 });
            Assert.That(last.HasMore, Is.False);
            Assert.That(last.NextCursorId, Is.Null);
            PropertyFieldOption option = last.Options.Single();
            Assert.That(option.Id, Is.EqualTo("opt/1"));
            Assert.That(option.IsReadOnly, Is.True);
            Assert.That(option.CreatedAt, Is.EqualTo(4400000000000));
            Assert.That(option.Parents, Is.EqualTo(new[] { "Colors" }));
            Assert.That(option.Attributes!["code"].GetInt32(), Is.EqualTo(4));
        }

        [Test]
        public async Task CreateSendsOnlyWritableFieldsAndNoIdentifier()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route));
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
                using JsonDocument json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement option = json.RootElement[0];
                Assert.That(option.EnumerateObject().Select(p => p.Name), Is.EquivalentTo(new[] { "name", "color", "attrs", "parents" }));
                Assert.That(option.GetProperty("parents")[0].GetString(), Is.EqualTo("Colors"));
                Assert.That(option.GetProperty("attrs").GetProperty("code").GetInt32(), Is.EqualTo(4));
                return ApiTestHttp.Json(HttpStatusCode.Created, "[" + Option + "]");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            PropertyFieldOption input = JsonSerializer.Deserialize<PropertyFieldOption>(Option)!;
            IList<PropertyFieldOption> created = await client.CreatePropertyFieldOptionsAsync("group/1", "type/2", "field/3", [input]);
            Assert.That(created.Single().Color, Is.EqualTo("#123456"));
        }

        [Test]
        public async Task WriteCapturesMutableOptionsBeforeAuthentication()
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var lookupStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseLookup = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using HttpClient http = new HttpClient(new DelegateHttpMessageHandler(async (request, token) =>
            {
                if (request.RequestUri!.AbsolutePath.EndsWith("/users/me", StringComparison.Ordinal))
                {
                    lookupStarted.SetResult();
                    await releaseLookup.Task.WaitAsync(token);
                    return ApiTestHttp.Json(HttpStatusCode.OK, """{"id":"user-1"}""");
                }

                using JsonDocument json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement option = json.RootElement[0];
                Assert.That(option.GetProperty("parents")[0].GetString(), Is.EqualTo("Colors"));
                Assert.That(option.GetProperty("attrs").GetProperty("code").GetInt32(), Is.EqualTo(4));
                return ApiTestHttp.Json(HttpStatusCode.Created, "[" + Option + "]");
            }));
            using MattermostClient client = ApiTestHttp.Client(http);
            PropertyFieldOption input = JsonSerializer.Deserialize<PropertyFieldOption>(Option)!;

            Task<IList<PropertyFieldOption>> creation = client.CreatePropertyFieldOptionsAsync("group/1", "type/2", "field/3", [input], timeout.Token);
            await lookupStarted.Task.WaitAsync(timeout.Token);
            input.Parents![0] = "Changed";
            input.Attributes!["code"] = JsonSerializer.SerializeToElement(8);
            releaseLookup.SetResult();
            await creation.WaitAsync(timeout.Token);
        }

        [Test]
        public async Task PatchDistinguishesOmittedValuesFromExplicitClears()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route));
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Patch));
                using JsonDocument json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
                JsonElement first = json.RootElement[0];
                Assert.That(first.EnumerateObject().Select(p => p.Name), Is.EquivalentTo(new[] { "name", "id" }));
                Assert.That(first.GetProperty("id").GetString(), Is.EqualTo("one"));
                JsonElement second = json.RootElement[1];
                Assert.That(second.GetProperty("parents").GetArrayLength(), Is.Zero);
                Assert.That(second.GetProperty("attrs").EnumerateObject(), Is.Empty);
                Assert.That(second.GetProperty("color").GetString(), Is.Empty);
                return ApiTestHttp.Json(HttpStatusCode.OK, json.RootElement.GetRawText());
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            IList<PropertyFieldOption> changed = await client.PatchPropertyFieldOptionsAsync("group/1", "type/2", "field/3",
            [
                new PropertyFieldOption { Id = "one", Name = "First" },
                new PropertyFieldOption { Id = "two", Name = "Second", Parents = [], Attributes = new Dictionary<string, JsonElement>(), Color = "" }
            ]);
            Assert.That(changed[1].Name, Is.EqualTo("Second"));
        }

        [Test]
        public async Task DeleteSendsAnArrayOfIdsInTheBody()
        {
            using HttpClient http = ApiTestHttp.Create(async (request, token) =>
            {
                Assert.That(request.Method, Is.EqualTo(HttpMethod.Delete));
                Assert.That(request.RequestUri!.PathAndQuery, Is.EqualTo(Route));
                string body = await request.Content!.ReadAsStringAsync(token);
                Assert.That(JsonSerializer.Deserialize<string[]>(body), Is.EqualTo(new[] { "opt/1", "next" }));
                return ApiTestHttp.Json(HttpStatusCode.OK, """{"status":"OK"}""");
            });
            using MattermostClient client = ApiTestHttp.Client(http);
            await client.DeletePropertyFieldOptionsAsync("group/1", "type/2", "field/3", ["opt/1", "next"]);
        }

        [Test]
        public async Task InvalidPagesAndWritesFailBeforeHttp()
        {
            using HttpClient http = ApiTestHttp.RejectRequests();
            using MattermostClient client = ApiTestHttp.Client(http);
            await Assert.ThrowsAsync<ArgumentException>(() => client.GetPropertyFieldOptionsAsync("g", "o", "f", new() { Since = 1 }));
            await Assert.ThrowsAsync<ArgumentException>(() => client.GetPropertyFieldOptionsAsync("g", "o", "f", new() { CursorId = "id" }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetPropertyFieldOptionsAsync("g", "o", "f", new() { PerPage = 201 }));
            await Assert.ThrowsAsync<ArgumentException>(() => client.PatchPropertyFieldOptionsAsync("g", "o", "f", [new() { Name = "No ID" }]));
            await Assert.ThrowsAsync<ArgumentException>(() => client.CreatePropertyFieldOptionsAsync("g", "o", "f", [new()]));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.CreatePropertyFieldOptionsAsync("g", "o", "f", []));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.DeletePropertyFieldOptionsAsync("g", "o", "f", new string[201]));
            await Assert.ThrowsAsync<ArgumentException>(() => client.DeletePropertyFieldOptionsAsync("g", "o", "f", [" "]));
            await Assert.ThrowsAsync<OperationCanceledException>(() => client.PatchPropertyFieldOptionsAsync("g", "o", "f", [], new CancellationToken(true)));
        }
    }
}
