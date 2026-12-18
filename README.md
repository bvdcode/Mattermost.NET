[![GitHub](https://img.shields.io/github/license/bvdcode/Mattermost.NET)](https://github.com/bvdcode/Mattermost.NET/blob/main/LICENSE.md)
[![Nuget](https://img.shields.io/nuget/dt/Mattermost.NET?color=%239100ff)](https://www.nuget.org/packages/Mattermost.NET/)
[![Static Badge](https://img.shields.io/badge/fuget-f88445?logo=readme&logoColor=white)](https://www.fuget.org/packages/Mattermost.NET)
[![GitHub Actions Workflow Status](https://img.shields.io/github/actions/workflow/status/bvdcode/Mattermost.NET/.github%2Fworkflows%2Fpublish-release.yml)](https://github.com/bvdcode/Mattermost.NET/actions)
[![NuGet version (Mattermost.NET)](https://img.shields.io/nuget/v/Mattermost.NET.svg?label=stable)](https://www.nuget.org/packages/Mattermost.NET/)
[![CodeFactor](https://www.codefactor.io/repository/github/bvdcode/Mattermost.NET/badge)](https://www.codefactor.io/repository/github/bvdcode/Mattermost.NET)
![GitHub repo size](https://img.shields.io/github/repo-size/bvdcode/Mattermost.NET)

<a id="readme-top"></a>

# Mattermost.NET

C# client for the Mattermost REST API and WebSocket events. Targets .NET Standard 2.0 and 2.1.

## Installation

```bash
dotnet add package Mattermost.NET
```

## Quick start

```csharp
using Mattermost;

const string server = "https://mm.example.com";
const string token = "your-personal-access-token-or-bot-token";
const string channelId = "target-channel-id";

using MattermostClient client = new MattermostClient(server, token);
await client.CreatePostAsync(channelId, "Hello from Mattermost.NET!");
```

## Documentation

- [Client setup](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/client.md): authentication, WebSockets, HTTP transport and client interfaces.
- [Messages and threads](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/messaging.md): posts, drafts, attachments, formatting and search.
- [Users and accounts](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/users.md): users, bots, access tokens, permissions and presence.
- [Teams and channels](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/teams-and-channels.md): membership, channel settings, shared channels and Calls.
- [Integrations](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/integrations.md): [slash commands](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/integrations.md#custom-slash-commands), webhooks, OAuth, interactive messages and plugins.
- [Server administration](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/administration.md): configuration, diagnostics, licenses and Cloud billing.
- [Files and data management](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/files-and-data.md): downloads, uploads, jobs, imports, exports and retention.
- [API coverage](https://github.com/bvdcode/Mattermost.NET/blob/main/API_COVERAGE.md): endpoint-to-method map for the verified Mattermost version.
- [Compatibility checks](https://github.com/bvdcode/Mattermost.NET/blob/main/docs/compatibility.md): behavior verified against specific server versions.

## Contributing

For a missing method or a compatibility issue, [open an issue](https://github.com/bvdcode/Mattermost.NET/issues/new?template=Blank+issue) with the Mattermost version, endpoint and expected behavior.

## License

[MIT](https://github.com/bvdcode/Mattermost.NET/blob/main/LICENSE.md) · [Contact](mailto:github-mattermost-net@belov.us)
