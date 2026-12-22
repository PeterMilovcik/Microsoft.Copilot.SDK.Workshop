using Microsoft.Copilot;

namespace Workshop.Factory;

public static class Instructor
{
    public static IReadOnlyList<Check> Checks { get; } = Array.AsReadOnly<Check>(
        [new(0, 495), new(4999, 495), new(5000, 0), new(5001, 0), new(100000, 0)]);
    private static readonly IReadOnlyList<Check> Above60 = Array.AsReadOnly<Check>(
        [new(0, 495), new(5999, 495), new(6000, 495), new(6001, 0), new(100000, 0)]);

    public static IReadOnlyList<Check> ChecksFor(Story story) => story == Story.Above60 ? Above60 : Checks;

    public static void Review(TestPlan plan, Story story = Story.Ship50)
    {
        Contracts.Validate(plan.Cases, story);
        int firstFree = story == Story.Above60 ? 6001 : 5000;
        if (plan.Cases.Any(c => c.Expected != (c.Cents < firstFree ? 495 : 0)))
            throw new InvalidDataException("Generated expectations conflict with the story. Review the test plan.");
    }
}

public sealed record Evidence(string[] Failures)
{
    public bool Green => Failures.Length == 0;
}

public static class TestAutomationFactory
{
    public static async Task<TestPlan> DesignAsync(CopilotClient client, Lab lab, ITrack track, CancellationToken ct)
    {
        var options = lab.Configure(new CreateSessionOptions { Tools = new() { AvailableTools = [] } });
        await using var tester = await client.CreateSessionAsync(options, ct);
        Console.WriteLine($"Tester session: story {track.Story} only; no developer candidate.");
        var artifact = await Lab.AskAsync(tester, track.Prompt(track.TesterPrompt), ct);
        var plan = track.ParseTests(artifact);
        Instructor.Review(plan, track.Story);
        Console.WriteLine($"Agentic Test Automation Factory: froze {plan.Cases.Length} tests from the story.");
        Console.WriteLine("Handoff to host: " + string.Join(", ", plan.Cases.Select(c => $"{c.Cents} -> {c.Expected}")));
        if (plan.Source is not null) Console.WriteLine(plan.Source);
        return plan;
    }

    public static Evidence Assess(TestPlan tests, Observation[] observations, Story story = Story.Ship50)
    {
        Instructor.Review(tests, story);
        var checks = tests.Cases.Concat(Instructor.ChecksFor(story)).ToArray();
        if (observations.Length != checks.Length) throw new InvalidDataException("Incomplete evidence.");
        var failures = new List<string>();
        for (int i = 0; i < checks.Length; i++)
        {
            var (cents, expected) = checks[i];
            var actual = observations[i];
            if (actual.Cents != cents || actual.Actual is not (0 or 495))
                throw new InvalidDataException("Invalid or mismatched observation.");
            string owner = i < tests.Cases.Length ? "tester" : "instructor";
            string row = $"{owner}: {cents} expected {expected}, actual {actual.Actual}";
            bool passed = expected == actual.Actual;
            Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {row}");
            if (!passed) failures.Add(row);
        }
        return new Evidence(failures.ToArray());
    }
}
