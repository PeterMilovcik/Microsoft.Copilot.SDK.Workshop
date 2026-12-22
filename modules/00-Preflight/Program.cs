using Microsoft.Copilot;
using Workshop;

if (args is ["setup", var slot, .. var fields]) return Setup.Select(slot, fields);
if (args is ["--live"] or ["--probe"] or ["--check-tester"] or ["--check-developer"])
{
    string target = args[0] switch { "--check-tester" => "tester", "--check-developer" => "developer", _ => "main" };
    return await Lab.RunAsync(args[0] == "--probe" ? [] : ["--live"], Capabilities.CheckAsync, target);
}
if (args is not ([] or ["--scripted"]))
{
    Console.Error.WriteLine("00: no flag for ping, --probe for scripted capabilities, --live for a selected model (may cost).");
    return 2;
}

using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
var home = Directory.CreateTempSubdirectory("ship-ping-");
try
{
    await using var client = new CopilotClient(new CopilotClientOptions
    {
        Mode = CopilotClientMode.Empty,
        Runtime = RuntimeConnection.ForInProcess(baseDirectory: home.FullName),
        GitHub = new() { UseLoggedInUser = false }
    });
    await client.StartAsync(deadline.Token);
    await client.PingAsync("SHIP-50", deadline.Token);
    Console.WriteLine("In-process ping OK | no session, credentials or model request.");
    return 0;
}
finally
{
    home.Delete(recursive: true);
}
