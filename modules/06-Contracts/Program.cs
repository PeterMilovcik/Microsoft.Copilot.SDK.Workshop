using Checkout;
using Microsoft.Copilot;
using Workshop;
using Workshop.Factory;

return await Lab.RunAsync(args, async (lab, ct) =>
{
    await using var client = lab.NewClient();
    await lab.StartAsync(client, ct);
    var options = lab.Configure(new CreateSessionOptions { Tools = new() { AvailableTools = [] } });
    await using var session = await client.CreateSessionAsync(options, ct);
    var json = await Lab.AskAsync(session, Lab.Prompt("rule"), ct);
    var change = new RuleTrack().ParseChange(json);
    Console.WriteLine($"Validated shape: {change.Rule}");
    foreach (int cents in new[] { 4999, 5000, 5001 })
        Console.WriteLine($"{cents}: baseline {Shipping.Quote(cents)}, candidate {Shipping.Quote(cents, change.Rule)}");
});
