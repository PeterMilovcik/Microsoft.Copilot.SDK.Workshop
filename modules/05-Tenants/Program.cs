using Microsoft.Copilot;
using Workshop;

return await Lab.RunAsync(args, async (lab, ct) =>
{
    await using var client = lab.NewClient();
    await lab.StartAsync(client, ct, tools: true);

    async Task<string> ReviewAsync(string store, string other)
    {
        var desk = new TicketDesk(store, "SHIP-50");
        var options = desk.Attach(new CreateSessionOptions());
        await using var session = await client.CreateSessionAsync(lab.Configure(options), ct);
        var answer = await Lab.AskAsync(session, Lab.Read("lookup"), ct);
        var journal = await session.GetEventsAsync(ct);
        if (!await desk.VerifiedAsync(session, ct) || !answer.Contains(store, StringComparison.OrdinalIgnoreCase)
            || journal.OfType<AssistantMessageEvent>().Any(e => e.Data.Content.Contains(other, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException($"Unexpected store evidence for {store}.");
        Console.WriteLine($"{store}: verified own lookup");
        return session.SessionId;
    }

    var ids = await Task.WhenAll(ReviewAsync("North", "South"), ReviewAsync("South", "North"));
    if (ids[0] == ids[1]) throw new InvalidDataException("Expected distinct sessions.");
    Console.WriteLine("One runtime, two sessions, two host-bound store identities.");
});
