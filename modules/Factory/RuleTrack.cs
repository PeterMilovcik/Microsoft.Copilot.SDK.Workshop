using Checkout;

namespace Workshop.Factory;

public sealed class RuleTrack(Story story = Story.Ship50) : ITrack
{
    public Story Story => story;
    public string DeveloperPrompt => "rule";
    public string TesterPrompt => "cases";

    public Candidate ParseChange(string json)
    {
        var rule = Contracts.Parse<ShippingRule>(json);
        rule.Validate();
        return new Candidate(rule);
    }

    public TestPlan ParseTests(string json)
    {
        var suite = Contracts.Parse<Suite>(json);
        Contracts.Validate(suite.Cases, Story);
        return new TestPlan(suite.Cases);
    }

    public Task<Observation[]> ExerciseAsync(Candidate change, TestPlan tests, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var observations = tests.Cases.Concat(Instructor.ChecksFor(Story))
            .Select(c => new Observation(c.Cents, Shipping.Quote(c.Cents, change.Rule))).ToArray();
        return Task.FromResult(observations);
    }
}
