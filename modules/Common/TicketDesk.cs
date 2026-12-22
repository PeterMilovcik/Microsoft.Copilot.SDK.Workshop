using Microsoft.Copilot;
using PermissionDecision = Microsoft.Copilot.Rpc.PermissionDecision;

namespace Workshop;

public sealed class TicketDesk(string store, string allowedTicket, bool permit = true)
{
    private int reads, invocations, decisions;
    public int Reads => Volatile.Read(ref reads);
    public int Invocations => Volatile.Read(ref invocations);
    public int Decisions => Volatile.Read(ref decisions);

    public async Task<bool> VerifiedAsync(CopilotSession session, CancellationToken ct)
    {
        var events = await session.GetEventsAsync(ct);
        var starts = events.OfType<ToolExecutionStartEvent>().Where(e => e.Data.ToolName == "read_ticket").ToArray();
        return Decisions == 1 && Invocations == 1 && Reads == 1 && starts.Length == 1
            && events.OfType<ToolExecutionCompleteEvent>().Any(e => e.Data.ToolCallId == starts[0].Data.ToolCallId && e.Data.Success);
    }

    public string ReadTicket(string ticket)
    {
        if (ticket != allowedTicket || ticket != "SHIP-50")
            return "Not authorized for this ticket.";
        Interlocked.Increment(ref reads);
        return $"Store: {store}. SHIP-50: free shipping from 5000 cents.";
    }

    public T Attach<T>(T options) where T : SessionOptionsBase
    {
        string Lookup(string ticket)
        {
            Interlocked.Increment(ref invocations);
            return ReadTicket(ticket);
        }
        var lookup = CopilotTool.DefineTool(Lookup,
            factoryOptions: new() { Name = "read_ticket", Description = "Read a ticket for the current store." });
        options.Tools = new() { Definitions = [lookup], AvailableTools = ["custom:read_ticket"] };
        options.Execution.MaxToolTurns = 2;
#pragma warning disable MCPSDK001 // PermissionDecision is a generated experimental RPC type.
        options.Permissions.OnRequest = (request, _) =>
        {
            Interlocked.Increment(ref decisions);
            bool allowed = permit && request is PermissionRequestCustomTool { ToolName: "read_ticket" }
                && request.ManagedApprovalRequired is not true;
            Console.WriteLine($"Permission: {(allowed ? "approve once" : "deny")}");
            return Task.FromResult(allowed ? PermissionDecision.ApproveOnce() : PermissionDecision.Reject());
        };
#pragma warning restore MCPSDK001
        options.Hooks.Handlers = new()
        {
            OnPreToolUse = (input, _) =>
            {
                Console.WriteLine(input.ToolName == "read_ticket" ? "Before tool: read_ticket" : "Before tool: unexpected");
                return Task.FromResult<PreToolUseHookOutput?>(null);
            },
            OnPostToolUse = (input, _) =>
            {
                Console.WriteLine(input.ToolName == "read_ticket" ? "After tool: read_ticket" : "After tool: unexpected");
                return Task.FromResult<PostToolUseHookOutput?>(null);
            }
        };
        return options;
    }
}
