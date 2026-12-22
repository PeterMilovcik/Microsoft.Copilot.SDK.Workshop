using Microsoft.Copilot;
using Workshop;

return await Lab.RunAsync(args, async (lab, ct) =>
{
    await using var client = lab.NewClient();
    await lab.StartAsync(client, ct);
    if (lab.Listing) return;

    var options = lab.Configure(new CreateSessionOptions { Tools = new() { AvailableTools = [] } });
    await using var session = await client.CreateSessionAsync(options, ct);
    using var turn = CancellationTokenSource.CreateLinkedTokenSource(ct);
    int calls = 0;
    using var started = session.On<ModelCallStartEvent>(_ => Interlocked.Increment(ref calls));
    using var stopOnFailure = session.On<ModelCallFailureEvent>(_ =>
    {
        if (!lab.Live) return; // Let the local provider's diagnostic reach SendAndWaitAsync.
        Console.Error.WriteLine("Model call failed. Check access, endpoint and model ID. Cancelling turn.");
        turn.Cancel();
    });
    AssistantMessageEvent? answer;
    try
    {
        answer = await session.SendAndWaitAsync(
            new MessageOptions { Prompt = Lab.Prompt("brief"), MaxToolTurns = 1 },
            TimeSpan.FromSeconds(40), turn.Token);
    }
    catch (Exception error) when (error is TimeoutException or OperationCanceledException)
    {
        await Lab.AbortAsync(session);
        throw;
    }
    if (string.IsNullOrWhiteSpace(answer?.Data.Content))
        throw new InvalidDataException("The turn ended without an answer.");
    Console.WriteLine($"Analyst: {answer.Data.Content}");
    Console.WriteLine($"Model start events observed: {calls}");
});
