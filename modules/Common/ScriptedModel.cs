using System.Net;
using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Workshop;

public sealed record WireRequest(string Model, string User, string[] Tools, bool ToolResult, string[] Roles);

// This replaces inference only. Sessions, streaming, callbacks and journaling run in the actual SDK.
internal sealed class ScriptedModel(WebApplication app, string wireModel) : IAsyncDisposable
{
    public const string Model = "shipping-fixture";
    public string WireModel => wireModel;
    private int requests;
    private readonly ConcurrentQueue<WireRequest> received = new();
    private readonly TaskCompletionSource stalled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Stalled => stalled.Task;
    public IReadOnlyList<WireRequest> Requests => received.ToArray();
    public string Endpoint => app.Urls.Single() + "/v1";

    public static async Task<ScriptedModel> StartAsync(CancellationToken ct, string wireModel)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(server => server.Listen(IPAddress.Loopback, 0));
        var app = builder.Build();
        var model = new ScriptedModel(app, wireModel);
        app.MapPost("/v1/chat/completions", model.CompleteAsync);
        await app.StartAsync(ct);
        return model;
    }

    private async Task CompleteAsync(HttpContext context)
    {
        var ct = context.RequestAborted;
        var body = await context.Request.ReadFromJsonAsync<JsonElement>(ct);
        int id = Interlocked.Increment(ref requests);
        string route = body.GetProperty("model").GetString() ?? "";
        if (id > 12 || route is not (Model or "review-wire" or "build-wire"))
        {
            context.Response.StatusCode = 400;
            return;
        }
        var messages = body.GetProperty("messages").EnumerateArray().ToArray();
        var user = messages.Last(m => m.GetProperty("role").GetString() == "user").GetProperty("content").ToString();
        var last = messages[^1];
        bool toolResult = last.GetProperty("role").GetString() == "tool";
        string[] tools = body.TryGetProperty("tools", out var list) && list.ValueKind == JsonValueKind.Array
            ? list.EnumerateArray().Select(t => t.GetProperty("function").GetProperty("name").GetString() ?? "").ToArray()
            : [];
        string[] roles = new[] { "ROLE-TESTER", "ROLE-DEVELOPER" }
            .Where(tag => messages.Any(m => m.GetProperty("role").GetString() is "system" or "developer"
                && m.GetProperty("content").ToString().Contains(tag))).ToArray();
        received.Enqueue(new(route, user, tools, toolResult, roles));
        if (user.Contains("[stall]"))
        {
            stalled.TrySetResult();
            await Task.Delay(TimeSpan.FromSeconds(15), ct);
            context.Response.StatusCode = 408;
            return;
        }
        bool mcp = user.Contains("[read-story]");
        bool call = (mcp || user.Contains("[lookup]")) && !toolResult;
        bool codeSession = messages.Any(m => m.GetProperty("role").GetString() == "user"
            && m.GetProperty("content").ToString().Contains("[code]"));
        bool above60 = messages.Any(m => m.GetProperty("role").GetString() == "user"
            && m.GetProperty("content").ToString().Contains("SHIP-60 |"));
        string? text = call ? "" : toolResult ? last.GetProperty("content").ToString()
            : above60 ? TransferReply(user) : Reply(user, codeSession);
        if (text is null)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { error = new { message = "No matching fixture. Check prompt markers and feedback." } }, ct);
            return;
        }
        var function = new { name = mcp ? "stories-read_story" : "read_ticket", arguments = """{"ticket":"SHIP-50"}""" };
        string reason = call ? "tool_calls" : "stop";
        if (!body.TryGetProperty("stream", out var stream) || !stream.GetBoolean())
        {
            object message = call
                ? new { role = "assistant", tool_calls = new[] { new { id = $"call_{id}", type = "function", function } } }
                : new { role = "assistant", content = text };
            await context.Response.WriteAsJsonAsync(new
            {
                id = $"chatcmpl-{id}", @object = "chat.completion", created = 1, model = route,
                choices = new[] { new { index = 0, message, finish_reason = reason } },
                usage = new { prompt_tokens = 30, completion_tokens = 10, total_tokens = 40 }
            }, ct);
            return;
        }
        context.Response.ContentType = "text/event-stream";

        async Task Send(object delta, string? finish = null)
        {
            var chunk = new
            {
                id = $"chatcmpl-{id}", @object = "chat.completion.chunk",
                created = 1, model = route, choices = new[] { new { index = 0, delta, finish_reason = finish } }
            };
            await context.Response.WriteAsync($"data: {JsonSerializer.Serialize(chunk)}\n\n", ct);
            await context.Response.Body.FlushAsync(ct);
        }

        await Send(new { role = "assistant" });
        if (call)
        {
            await Send(new { tool_calls = new[] { new { index = 0, id = $"call_{id}", type = "function", function } } });
        }
        else
        {
            foreach (var chars in text.Chunk(16))
                await Send(new { content = new string(chars) });
        }
        await Send(new { }, reason);
        await context.Response.WriteAsync("data: [DONE]\n\n", ct);
    }

    private static string? TransferReply(string prompt)
    {
        if (prompt.Contains("[cases]"))
            return """{"cases":[{"cents":5999,"expected":495},{"cents":6000,"expected":495},{"cents":6001,"expected":0}]}""";
        if (prompt.Contains("[rule]")) return """{"threshold":6000,"comparison":">="}""";
        if (prompt.Contains("[repair]") && prompt.Contains("6000 expected 495, actual 0"))
            return """{"threshold":6000,"comparison":">"}""";
        return null;
    }

    private static string? Reply(string prompt, bool codeSession)
    {
        if (prompt.Contains("[follow-up]")) return "Check the threshold and its two immediate neighbors.";
        if (prompt.Contains("[brief]")) return "Charge 495 cents below 5000 cents; shipping is free starting at 5000.";
        if (prompt.Contains("[lookup]")) return "";
        if (prompt.Contains("[cases]"))
            return """{"cases":[{"cents":4999,"expected":495},{"cents":5000,"expected":0},{"cents":5001,"expected":0}]}""";
        if (prompt.Contains("[rule]")) return """{"threshold":5000,"comparison":">"}""";
        if (prompt.Contains("[tests]"))
            return """{"source":"static void Tests() { Check(4999, 495); Check(5000, 0); Check(5001, 0); }"}""";
        if (prompt.Contains("[code]"))
            return """{"source":"static bool Free(int cents) => cents > 5000;"}""";
        if (prompt.Contains("[repair]") && prompt.Contains("5000 expected 0, actual 495"))
            return codeSession
                ? """{"source":"static bool Free(int cents) => cents >= 5000;"}"""
                : """{"threshold":5000,"comparison":">="}""";
        return null;
    }

    public ValueTask DisposeAsync() => app.DisposeAsync();
}
