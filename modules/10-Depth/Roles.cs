using System.Diagnostics;
using Microsoft.Copilot;
using PermissionDecision = Microsoft.Copilot.Rpc.PermissionDecision;

namespace Workshop.Depth;

internal static class Roles
{
    private const string Lookup = "stories-read_story";

    public static async Task RunAsync(Lab lab, CancellationToken ct)
    {
        await using var client = lab.NewClient();
        await client.StartAsync(ct);
        await RunRoleAsync(client, lab, "tester", "review-wire", ct);
        await RunRoleAsync(client, lab, "developer", "build-wire", ct);
    }

#pragma warning disable MCPSDK001 // Provider catalog, agent and MCP status, permission decisions.
    private static async Task RunRoleAsync(CopilotClient client, Lab lab, string role, string wire, CancellationToken ct)
    {
        bool tester = role == "tester";
        var options = new CreateSessionOptions
        {
            Model = role,
            Inference = new() { Models = [new() { Id = role, Provider = "classroom", WireModel = wire }] },
            Agents = new()
            {
                Definitions =
                [
                    new() { Name = "tester", Prompt = "ROLE-TESTER: read the ticket before planning.", Tools = [Lookup] },
                    new() { Name = "developer", Prompt = "ROLE-DEVELOPER: propose a rule, no tools.", Tools = [] }
                ],
                Selected = role
            },
            Tools = new() { AvailableTools = tester ? ["mcp:" + Lookup] : [] },
            Execution = new() { MaxToolTurns = tester ? 2u : 1u }
        };
        int grants = 0;
        if (tester)
        {
            options.Mcp.Servers = new Dictionary<string, McpServerConfig>
            {
                ["stories"] = new McpStdioServerConfig
                {
                    Command = "dotnet", Args = [typeof(StoryServer).Assembly.Location, "--story-server"],
                    Tools = ["read_story"], DeferTools = CopilotToolDefer.Never
                }
            };
            options.Permissions.OnRequest = (request, _) =>
            {
                Console.WriteLine(request is PermissionRequestMcp call
                    ? $"MCP permission: {call.ServerName}/{call.ToolName}; readonly={call.ReadOnly}"
                    : $"Not an MCP request: {request.Kind}");
                bool allow = request is PermissionRequestMcp { ServerName: "stories", ToolName: Lookup, ReadOnly: true }
                    && request.ManagedApprovalRequired is not true;
                if (allow) Interlocked.Increment(ref grants);
                return Task.FromResult(allow ? PermissionDecision.ApproveOnce() : PermissionDecision.Reject());
            };
        }

        int before = lab.LocalRequests.Count;
        await using var session = await client.CreateSessionAsync(lab.Configure(options), ct);
        var current = await session.Rpc.Agent.GetCurrentAsync(ct);
        if (current.Agent?.Name != role) throw new InvalidDataException($"Wrong selected agent for {role}.");
        if (tester)
        {
            using var ready = CancellationTokenSource.CreateLinkedTokenSource(ct);
            ready.CancelAfter(TimeSpan.FromSeconds(12));
            while (!(await session.Rpc.Mcp.ListAsync(ready.Token)).Servers.Any(s =>
                s.Name == "stories" && s.Status == McpServerStatus.Connected))
                await Task.Delay(100, ready.Token);
        }

        int starts = 0, finishes = 0, usageEvents = 0;
        var watch = Stopwatch.StartNew();
        using var start = session.On<ModelCallStartEvent>(_ => Interlocked.Increment(ref starts));
        using var finish = session.On<ModelCallFinishedEvent>(e =>
        {
            Interlocked.Increment(ref finishes);
            Console.WriteLine($"Dispatch: {e.Data.Outcome}; duration={e.Data.DispatchDuration}");
        });
        using var usage = session.On<AssistantUsageEvent>(e =>
        {
            Interlocked.Increment(ref usageEvents);
            Console.WriteLine($"Fixture usage: in={e.Data.InputTokens}, out={e.Data.OutputTokens}");
        });
        using var evidence = session.On<ToolExecutionStartEvent>(e =>
            Console.WriteLine($"Tool: {e.Data.ToolName}; server={e.Data.McpServerName}, method={e.Data.McpToolName}"));
        string reply = await Lab.AskAsync(session, tester ? "[read-story] Read SHIP-50." : Lab.Prompt("rule"), ct);
        watch.Stop();
        var requests = lab.LocalRequests.Skip(before).ToArray();
        var history = await session.GetEventsAsync(ct);
        var tools = history.OfType<ToolExecutionStartEvent>().ToArray();
        var done = history.OfType<ToolExecutionCompleteEvent>().ToArray();
        Console.WriteLine($"Selected {role}: wire={string.Join(",", requests.Select(r => r.Model))}; " +
            $"starts={starts}, finishes={finishes}, usage events={usageEvents}, elapsed={watch.ElapsedMilliseconds}ms");
        int expected = tester ? 2 : 1;
        if (requests.Length != expected || starts != expected || finishes != expected || requests.Any(r => r.Model != wire))
            throw new InvalidDataException("Wire route or model events differ from the selected configuration.");
        string marker = tester ? "ROLE-TESTER" : "ROLE-DEVELOPER";
        if (requests.Any(r => !r.Roles.SequenceEqual([marker])))
            throw new InvalidDataException("Expected only the selected role's prompt on the wire.");
        if (tester)
        {
            if (!requests[0].Tools.SequenceEqual([Lookup]) || requests[0].ToolResult || !requests[1].ToolResult
                || tools.Length != 1 || tools[0].Data.ToolName != Lookup || tools[0].Data.McpServerName != "stories"
                || tools[0].Data.McpToolName != "read_story" || done.Length != 1
                || done[0].Data.ToolCallId != tools[0].Data.ToolCallId || !done[0].Data.Success
                || grants != 1 || !reply.Contains("The Paper Kite store"))
                throw new InvalidDataException($"MCP mismatch: advertised={requests[0].Tools.Length}, grants={grants}, " +
                    $"starts={tools.Length}, completions={done.Length}, story={reply.Contains("The Paper Kite store")}.");
            Console.WriteLine("Tester: one correlated, successful MCP story lookup.");
        }
        else
        {
            if (requests[0].Tools.Length != 0 || tools.Length != 0 || done.Length != 0)
                throw new InvalidDataException("Developer unexpectedly had tools.");
            Console.WriteLine("Developer: no tools advertised or called.");
        }
    }
#pragma warning restore MCPSDK001
}
