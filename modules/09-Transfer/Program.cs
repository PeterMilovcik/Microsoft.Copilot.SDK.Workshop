using Microsoft.Copilot;
using Workshop;
using Workshop.Factory;

if (args is not ([] or ["--scripted"] or ["--practice"]))
{
    Console.Error.WriteLine("Local transfer lab: omit flags for the solution or use --practice.");
    return 2;
}

return await Lab.RunAsync([], async (lab, ct) =>
{
    var track = new RuleTrack(Story.Above60);
    if (args is not ["--practice"])
    {
        await SoftwareFactory.RunAsync(lab, track, ct);
        return;
    }

    await using var client = lab.NewClient();
    await lab.StartAsync(client, ct);
    var plan = await TestAutomationFactory.DesignAsync(client, lab, track, ct);

    // Replace this stop with the developer session, bounded evaluation and human gate.
    throw new InvalidDataException("Practice: wire the developer to the reviewed plan before continuing.");
});
