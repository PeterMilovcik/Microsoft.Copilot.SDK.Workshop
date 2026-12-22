using Microsoft.Copilot;
using Workshop;

bool deny = args is ["--deny"];
bool wrongScope = args is ["--wrong-scope"];
return await Lab.RunAsync(deny || wrongScope ? [] : args, async (lab, ct) =>
{
    var desk = new TicketDesk("Paper Kite", wrongScope ? "SHIP-51" : "SHIP-50", permit: !deny);
    Console.WriteLine($"Out-of-scope probe: {desk.ReadTicket("SHIP-51")}");
    await using var client = lab.NewClient();
    await lab.StartAsync(client, ct, tools: true);
    var options = desk.Attach(new CreateSessionOptions());
    await using var session = await client.CreateSessionAsync(lab.Configure(options), ct);
    string answer;
    try
    {
        answer = await Lab.AskAsync(session, Lab.Read("lookup"), ct);
    }
    catch (InvalidDataException) when (deny && desk.Decisions == 1 && desk.Invocations == 0)
    {
        throw new InvalidDataException("Permission denied before the handler ran.");
    }
    finally
    {
        Console.WriteLine($"Decisions: {desk.Decisions}; handler calls: {desk.Invocations}; authorized reads: {desk.Reads}");
    }
    if (!await desk.VerifiedAsync(session, ct))
        throw new InvalidDataException("Expected one completed, authorized read_ticket call. Check permission and scope.");
    Console.WriteLine("Matched read_ticket start and successful completion.");
    if (!lab.Live) Console.WriteLine($"Tool-backed response: {answer}");
});
