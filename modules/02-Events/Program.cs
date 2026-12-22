using System.Diagnostics;
using Microsoft.Copilot;
using Workshop;

bool recover = args is ["--recover"];
return await Lab.RunAsync(recover ? [] : args, async (lab, ct) =>
{
    await using var client = lab.NewClient();
    await lab.StartAsync(client, ct);
    var options = lab.Configure(new CreateSessionOptions
    {
        Tools = new() { AvailableTools = [] },
        Events = new() { Streaming = true }
    });
    if (recover)
    {
        await using var slow = await client.CreateSessionAsync(options, ct);
        using var attempt = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var pending = Lab.AskAsync(slow, "[stall] Hold this local response.", attempt.Token);
        var arrived = lab.WaitForStalledRequestAsync(ct);
        if (await Task.WhenAny(pending, arrived) == pending)
        {
            await pending;
            throw new InvalidDataException("Expected a stalled request.");
        }
        await arrived;
        Console.WriteLine("Local model received the request. Cancelling in flight.");
        attempt.Cancel();
        try
        {
            await pending;
            throw new InvalidDataException("Cancelled request unexpectedly completed.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            Console.WriteLine("Starting a fresh session for recovery.");
        }
    }
    await using var session = await client.CreateSessionAsync(options, ct);
    var watch = Stopwatch.StartNew();
    int deltas = 0;
    using var tokens = session.On<AssistantMessageDeltaEvent>(e =>
    {
        if (string.IsNullOrEmpty(e.Data.DeltaContent)) return;
        if (Interlocked.Increment(ref deltas) == 1)
            Console.WriteLine($"First delta: {watch.ElapsedMilliseconds} ms");
        Console.Write(e.Data.DeltaContent);
    });
    using var errors = session.On<SessionErrorEvent>(_ => Console.Error.WriteLine("Turn failed; no partial artifact accepted."));
    using var completed = session.On<AssistantMessageEvent>(_ =>
    {
        if (deltas > 0) Console.WriteLine();
    });
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
    timeout.CancelAfter(TimeSpan.FromSeconds(30));
    var final = await Lab.AskAsync(session, Lab.Prompt("brief"), timeout.Token);
    if (deltas == 0) Console.WriteLine(final);
    Console.WriteLine($"Completed: {deltas} deltas, {final.Length} final characters");
});
