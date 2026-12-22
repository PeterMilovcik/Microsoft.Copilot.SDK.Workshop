using Microsoft.Copilot;
using Workshop;

return await Lab.RunAsync(args, async (lab, ct) =>
{
    OwnedSession journal;
    var firstPrompt = Lab.Prompt("brief");
    await using (var first = lab.NewClient())
    {
        await lab.StartAsync(first, ct, tools: true);
        var create = new TicketDesk("Paper Kite", "SHIP-50").Attach(new CreateSessionOptions());
        create.Execution.MaxToolTurns = 1; // The initial brief needs no tool follow-up.
        await using var session = await first.CreateSessionAsync(lab.Configure(create), ct);
        journal = new OwnedSession("Paper Kite", session.SessionId);
        Console.WriteLine(await Lab.AskAsync(session, firstPrompt, ct));
    }

    // A new child runtime reopens the journal. The old delegates and credentials aren't the journal.
    try
    {
        journal.For("Other store");
        throw new InvalidDataException("Wrong owner accepted.");
    }
    catch (UnauthorizedAccessException)
    {
        Console.WriteLine("Other store denied before resume.");
    }
    string sessionId = journal.For("Paper Kite");
    await using var second = lab.NewClient();
    await lab.StartAsync(second, ct, tools: true);
    var desk = new TicketDesk("Paper Kite", "SHIP-50");
    var resume = desk.Attach(new ResumeSessionOptions());
    await using var resumed = await second.ResumeSessionAsync(sessionId, lab.Configure(resume), ct);
    var history = await resumed.GetEventsAsync(ct);
    if (!history.OfType<UserMessageEvent>().Any(e => e.Data.Content == firstPrompt)
        || !history.OfType<AssistantMessageEvent>().Any())
        throw new InvalidDataException("Original exchange not found in the resumed journal.");
    Console.WriteLine("Cold resume: prior user and assistant events recovered.");
    Console.WriteLine(await Lab.AskAsync(resumed, Lab.Read("lookup"), ct));
    if (!await desk.VerifiedAsync(resumed, ct))
        throw new InvalidDataException("Resumed turn did not use the rebound tool exactly once.");
});
