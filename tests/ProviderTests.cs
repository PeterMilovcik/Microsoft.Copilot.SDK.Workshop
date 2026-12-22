using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Copilot;
using Microsoft.Extensions.Logging;
using Workshop.Factory;

namespace Workshop.Tests;

public class ProviderTests
{
    [Theory]
    [InlineData("openai model https://other.example/v1")]
    [InlineData("anthropic model responses")]
    [InlineData("gemini model https://other.example/v1")]
    [InlineData("copilot model extra")]
    [InlineData("gateway model http://other.example/v1")]
    [InlineData("gateway model https://user@other.example/v1")]
    [InlineData("gateway model https://other.example/v1?key=example")]
    [InlineData("gateway model https://other.example/v1#private")]
    [InlineData("azure deployment https://approved.openai.azure.com.other.example/openai/v1")]
    [InlineData("azure deployment https://approved.openai.azure.com/api/projects/abc")]
    [InlineData("ollama model http://external.example/v1")]
    [InlineData("foundry-local model")]
    [InlineData("lmstudio model http://localhost:1234/v1/../chat")]
    [InlineData("claude-code model")]
    public void RejectsUntrustedOrUnsupportedRoutes(string settings) =>
        Assert.Throws<InvalidDataException>(() => ProviderProfile.Parse("main", settings.Split(' ')));

    [Fact]
    public void AKeyIsBoundToOneRoleProviderAndApprovedEndpoint()
    {
        var route = ProviderProfile.Parse("tester", "gateway", "demo", "https://approved.example/v1");
        var options = new CreateSessionOptions();
        Assert.Throws<InvalidDataException>(() => route.Configure(options, name =>
            name == "WORKSHOP_TESTER_GATEWAY_TRUST" ? "https://other.example/v1" : throw new InvalidOperationException()));
        Assert.Throws<InvalidDataException>(() => route.Configure(options, name => name switch
        {
            "WORKSHOP_TESTER_GATEWAY_TRUST" => "https://approved.example/v1",
            "WORKSHOP_TESTER_GATEWAY_KEY" => null,
            _ => throw new InvalidOperationException("Must not search another role or provider for a key.")
        }));
    }

    [Fact]
    public async Task SeparateEndpointsReceiveOnlyTheirFactoryRole()
    {
        int exit = await Lab.RunHybridAsync(false, async (tester, developer, ct) =>
        {
            var track = new RuleTrack();
            TestPlan plan;
            await using (var first = tester.NewClient())
                plan = await TestAutomationFactory.DesignAsync(first, tester, track, ct);
            await using var second = developer.NewClient();
            var options = developer.Configure(new CreateSessionOptions { Tools = new() { AvailableTools = [] } });
            await using var session = await second.CreateSessionAsync(options, ct);
            await SoftwareFactory.IterateAsync(track, plan, prompt => Lab.AskAsync(session, prompt, ct), ct);
            var test = Assert.Single(tester.LocalRequests);
            Assert.Equal("review-wire", test.Model);
            Assert.Contains("[cases]", test.User);
            Assert.DoesNotContain("[rule]", test.User);
            Assert.Equal(2, developer.LocalRequests.Count);
            Assert.All(developer.LocalRequests, request =>
            {
                Assert.Equal("build-wire", request.Model);
                Assert.DoesNotContain("[cases]", request.User);
                Assert.Empty(request.Tools);
            });
            Assert.Contains("[rule]", developer.LocalRequests[0].User);
            Assert.Contains("5000 expected 0, actual 495", developer.LocalRequests[1].User);
        });
        Assert.Equal(0, exit);
    }

    [Theory]
    [InlineData("openai example", "/v1/chat/completions", "Authorization")]
    [InlineData("azure deployment https://class.openai.azure.com/openai/v1 responses", "/openai/v1/responses", "Authorization")]
    [InlineData("gateway team/model https://approved.example/v1", "/v1/chat/completions", "Authorization")]
    [InlineData("anthropic example", "/v1/messages", "x-api-key")]
    [InlineData("gemini example", "/v1beta/interactions", "x-goog-api-key")]
    [InlineData("ollama example:7b", "/v1/chat/completions", null)]
    [InlineData("lmstudio example", "/v1/chat/completions", null)]
    [InlineData("foundry-local example http://localhost:5555/v1", "/v1/chat/completions", null)]
    public async Task SdkUsesExpectedWireModelPathAndOnlyTheSelectedCredential(string fields, string path, string? header)
    {
        var route = ProviderProfile.Parse("developer", fields.Split(' '));
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.Listen(IPAddress.Loopback, 0));
        await using var server = builder.Build();
        var seen = new ConcurrentQueue<(string Path, string? Model, bool Auth, bool Clean)>();
        server.Run(async context =>
        {
            var request = context.Request;
            var body = await request.ReadFromJsonAsync<JsonElement>();
            string? model = body.TryGetProperty("model", out var id) ? id.GetString() : null;
            bool auth = new[] { "Authorization", "x-api-key", "x-goog-api-key" }.All(h =>
                h == header ? request.Headers[h] == (h == "Authorization" ? "Bearer fixture-only" : "fixture-only")
                    : !request.Headers.ContainsKey(h));
            seen.Enqueue((request.Path.Value!, model, auth,
                !request.QueryString.HasValue && !body.GetRawText().Contains("fixture-only")));
            // A deliberate provider rejection also exercises the no-fallback failure path.
            context.Response.StatusCode = 400;
            context.Response.Headers["x-should-retry"] = "false";
            await context.Response.WriteAsJsonAsync(new { error = new { message = "Synthetic rejection" } });
        });
        await server.StartAsync();
        int exit = await Lab.RunAsync([], async (lab, ct) =>
        {
            await using var client = lab.NewClient();
            var options = lab.Configure(new CreateSessionOptions { Tools = new() { AvailableTools = [] } });
            route.Configure(options, name =>
            {
                if (route.Local) throw new InvalidOperationException("A local runtime must not request a key.");
                Assert.StartsWith($"WORKSHOP_DEVELOPER_{route.Provider.ToUpperInvariant()}_", name);
                return name.EndsWith("_TRUST", StringComparison.Ordinal) ? route.Endpoint : "fixture-only";
            });
#pragma warning disable MCPSDK001 // Substitute only the origin; keep the SDK's actual provider and base path.
            var config = Assert.Single(options.Inference.Providers!);
            config.BaseUrl = server.Urls.Single() + new Uri(config.BaseUrl).AbsolutePath.TrimEnd('/');
#pragma warning restore MCPSDK001
            await using var session = await client.CreateSessionAsync(options, ct);
            await Lab.AskAsync(session, Lab.Prompt("brief"), ct);
        });
        var actual = Assert.Single(seen);
        Assert.Equal(path, actual.Path);
        Assert.Equal(route.Model, actual.Model);
        Assert.True(actual.Auth, "Missing or unintended provider credential.");
        Assert.True(actual.Clean, "Unexpected query string or credential in request body.");
        Assert.Equal(1, exit);
    }
}
