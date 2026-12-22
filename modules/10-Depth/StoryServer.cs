using System.Text.Json;

namespace Workshop.Depth;

// A local teaching fixture: one JSON-RPC message per line. stdout is exclusively MCP.
internal static class StoryServer
{
    public static async Task<int> ServeAsync()
    {
        var tool = new
        {
            name = "read_story", description = "Read only the public classroom story SHIP-50.",
            annotations = new { readOnlyHint = true },
            inputSchema = new
            {
                type = "object", properties = new { ticket = new { type = "string" } },
                required = new[] { "ticket" }, additionalProperties = false
            }
        };
        while (await Console.In.ReadLineAsync() is { } line)
        {
            using var request = JsonDocument.Parse(line);
            var root = request.RootElement;
            if (!root.TryGetProperty("id", out var id)) continue;
            object? result = root.GetProperty("method").GetString() switch
            {
                "initialize" => new
                {
                    protocolVersion = root.GetProperty("params").GetProperty("protocolVersion").GetString(),
                    capabilities = new { tools = new { } },
                    serverInfo = new { name = "stories", version = "1.0" }
                },
                "ping" => new { },
                "tools/list" => new { tools = new[] { tool } },
                "tools/call" => Read(root.GetProperty("params")),
                _ => null
            };
            string response = result is null
                ? JsonSerializer.Serialize(new { jsonrpc = "2.0", id, error = new { code = -32601, message = "Unsupported method" } })
                : JsonSerializer.Serialize(new { jsonrpc = "2.0", id, result });
            await Console.Out.WriteLineAsync(response);
        }
        return 0;
    }

    private static object Read(JsonElement call)
    {
        bool allowed = call.TryGetProperty("name", out var name) && name.ValueEquals("read_story")
            && call.TryGetProperty("arguments", out var args) && args.ValueKind == JsonValueKind.Object
            && args.EnumerateObject().Count() == 1 && args.TryGetProperty("ticket", out var ticket)
            && ticket.ValueEquals("SHIP-50");
        string text = allowed ? Lab.Read("story") : "Story not authorized.";
        return new { isError = !allowed, content = new[] { new { type = "text", text } } };
    }
}
