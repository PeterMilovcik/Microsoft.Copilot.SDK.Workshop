using Microsoft.Copilot;

namespace Workshop.Factory;

public static class SoftwareFactory
{
    public static async Task RunAsync(Lab lab, ITrack track, CancellationToken ct)
    {
        await using var client = lab.NewClient();
        await lab.StartAsync(client, ct);
        var plan = await TestAutomationFactory.DesignAsync(client, lab, track, ct);
        await DevelopAsync(client, lab, track, plan, ct);
    }

    public static async Task RunHybridAsync(Lab tester, Lab developer, CancellationToken ct)
    {
        var track = new RuleTrack();
        TestPlan plan;
        await using (var first = tester.NewClient())
        {
            await tester.StartAsync(first, ct);
            plan = await TestAutomationFactory.DesignAsync(first, tester, track, ct);
        }
        await using var second = developer.NewClient();
        await developer.StartAsync(second, ct);
        await DevelopAsync(second, developer, track, plan, ct);
    }

    private static async Task DevelopAsync(CopilotClient client, Lab lab, ITrack track, TestPlan plan, CancellationToken ct)
    {
        Console.WriteLine($"Developer session: story {track.Story}; tests stay with the host.");
        var options = lab.Configure(new CreateSessionOptions { Tools = new() { AvailableTools = [] } });
        await using var developer = await client.CreateSessionAsync(options, ct);

        await IterateAsync(track, plan, prompt => Lab.AskAsync(developer, prompt, ct), ct);
        await ReviewAsync(ct);
    }

    public static async Task ReviewAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Console.WriteLine("Human gate: inspect the candidate and evidence. Type RELEASE for a simulated approval.");
        string? decision = Console.IsInputRedirected ? null : await Task.Run(Console.ReadLine, ct).WaitAsync(ct);
        ct.ThrowIfCancellationRequested();
        Console.WriteLine(decision == "RELEASE" ? "APPROVED (simulation only)" : "HOLD (default; nothing deployed)");
    }

    public static async Task IterateAsync(ITrack track, TestPlan plan, Func<string, Task<string>> develop,
        CancellationToken ct)
    {
        Instructor.Review(plan, track.Story);
        string prompt = track.Prompt(track.DeveloperPrompt);
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            var change = track.ParseChange(await develop(prompt));
            Console.WriteLine($"Candidate {attempt}: {change.Source ?? change.Rule.ToString()}");
            var actual = await track.ExerciseAsync(change, plan, ct);
            var evidence = TestAutomationFactory.Assess(plan, actual, track.Story);
            Console.WriteLine($"Attempt {attempt}: {(evidence.Green ? "GREEN" : "RED")}");
            if (evidence.Green) return;
            if (attempt == 2) break;
            Console.WriteLine($"Feedback to developer: {evidence.Failures.Length} failed rows; one repair remaining.");
            prompt = $"{Lab.Read("repair")}\n{string.Join('\n', evidence.Failures)}";
        }
        throw new InvalidDataException("Repair budget exhausted. No release.");
    }
}
