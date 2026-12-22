using System.Text.Json;
using Microsoft.Copilot;
using Workshop;
using Workshop.Factory;

internal static class Capabilities
{
    public static async Task CheckAsync(Lab lab, CancellationToken ct)
    {
        await using var client = lab.NewClient();
        await lab.StartAsync(client, ct);
        if (lab.Listing) return;
        Console.WriteLine("Capability check: up to 3 logical model turns. No automatic retry or fallback.");
        int deltas = 0;
        bool structured;
        var options = lab.Configure(new CreateSessionOptions
        {
            Tools = new() { AvailableTools = [] }, Events = new() { Streaming = true }
        });
        await using (var session = await client.CreateSessionAsync(options, ct))
        {
            using var subscription = session.On<AssistantMessageDeltaEvent>(e =>
            {
                if (!string.IsNullOrEmpty(e.Data.DeltaContent)) Interlocked.Increment(ref deltas);
            });
            string text = await Lab.AskAsync(session, Lab.Prompt("rule"), ct);
            Console.WriteLine("01 response: observed a nonempty final answer.");
            Console.WriteLine($"02 streaming: {deltas} nonempty SDK deltas.");
            try
            {
                new RuleTrack().ParseChange(text);
                structured = true;
            }
            catch (Exception error) when (error is JsonException or InvalidDataException)
            {
                structured = false;
            }
        }
        Console.WriteLine(structured ? "06-08: valid rule JSON observed; plan and code generation still unproven."
            : "06-08: invalid rule JSON. Use scripted mode for contracts and factories.");
        if (deltas == 0) Console.WriteLine("02: use scripted mode to observe deltas.");
        if (lab.CatalogTools is false)
            throw new InvalidDataException("03-05: catalog reports no tools; skipped lookup. Use scripted mode.");

        Console.WriteLine("03-05: checking one scoped read_ticket call. If it fails, use scripted mode.");
        var desk = new TicketDesk("Paper Kite", "SHIP-50");
        var lookup = desk.Attach(new CreateSessionOptions());
        await using var toolSession = await client.CreateSessionAsync(lab.Configure(lookup), ct);
        await Lab.AskAsync(toolSession, Lab.Read("lookup"), ct);
        if (!await desk.VerifiedAsync(toolSession, ct))
            throw new InvalidDataException("03-05: no single authorized, completed ticket lookup. Use scripted mode.");
        Console.WriteLine("03-05: one authorized read_ticket start and completion matched.");
        if (!structured || deltas == 0)
            throw new InvalidDataException("Partial capability evidence only. Follow the recommendations above.");
        Console.WriteLine("All four signals observed for this run, not a guarantee for later tasks.");
    }
}
