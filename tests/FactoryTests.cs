using System.Text.Json;
using Checkout;
using Workshop.Factory;

namespace Workshop.Tests;

public class FactoryTests
{
    private const string Red = """{"threshold":5000,"comparison":">"}""";
    private const string Green = """{"threshold":5000,"comparison":">="}""";
    private static TestPlan Plan() => new([new(4999, 495), new(5000, 0), new(5001, 0)]);

    [Fact]
    public async Task TransferRejectsStaleAndInclusivePlansBeforeDevelopment()
    {
        var track = new RuleTrack(Story.Above60);
        var inclusive = new TestPlan([new(5999, 495), new(6000, 0), new(6001, 0)]);
        foreach (var plan in new[] { Plan(), inclusive })
            await Assert.ThrowsAsync<InvalidDataException>(() => SoftwareFactory.IterateAsync(track, plan,
                _ => throw new InvalidOperationException("Developer must not run"), CancellationToken.None));
        Assert.Contains(new Check(6000, 495), Instructor.ChecksFor(Story.Above60));
    }

    [Theory]
    [InlineData("""{"threshold":5000,"comparison":">=","publish":true}""")]
    [InlineData("""{"threshold":5001,"threshold":5000,"comparison":">="}""")]
    [InlineData("""{"threshold":"5000","comparison":">="}""")]
    [InlineData("""{"threshold":5000}""")]
    [InlineData("```json\n{}\n```")]
    public void RejectsAmbiguousOrMalformedArtifacts(string json) =>
        Assert.Throws<JsonException>(() => new RuleTrack().ParseChange(json));

    [Theory]
    [InlineData(0, ">")]
    [InlineData(100001, ">=")]
    [InlineData(5000, "==")]
    public void CheckoutRejectsUnapprovedRules(int threshold, string op) =>
        Assert.Throws<InvalidDataException>(() => Shipping.Quote(100, new ShippingRule(threshold, op)));

    [Fact]
    public void EmptyDuplicateNullAndOffBoundaryCasesCannotPass()
    {
        Assert.Throws<InvalidDataException>(() => Contracts.Validate([]));
        Assert.Throws<InvalidDataException>(() => Contracts.Validate([.. Plan().Cases, new(5000, 0)]));
        Assert.Throws<InvalidDataException>(() => Contracts.Validate([new(1, 495), new(2, 495), new(3, 495)]));
        Assert.Throws<InvalidDataException>(() => new RuleTrack().ParseTests(
            """{"cases":[null,{"cents":5000,"expected":0},{"cents":5001,"expected":0}]}"""));
    }

    [Fact]
    public async Task TesterCannotBlessTheBoundaryDefect()
    {
        var plan = Plan();
        plan.Cases[1] = new(5000, 495);
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            SoftwareFactory.IterateAsync(new RuleTrack(), plan,
                _ => throw new InvalidOperationException("Developer must not run"), CancellationToken.None));
    }

    [Fact]
    public async Task IndependentChecksCanBlockAGreenGeneratedSuite()
    {
        var track = new RuleTrack();
        var plan = Plan();
        var output = await track.ExerciseAsync(track.ParseChange(Green), plan, CancellationToken.None);
        Assert.Throws<InvalidDataException>(() => TestAutomationFactory.Assess(plan, output[..3]));
        output[^1] = new(100000, 495);
        var result = TestAutomationFactory.Assess(plan, output);
        Assert.False(result.Green);
        Assert.Contains("instructor: 100000", Assert.Single(result.Failures));
    }

    [Fact]
    public async Task SendsOnlyFailureEvidenceThenRetestsTheSameSuite()
    {
        var prompts = new List<string>();
        await SoftwareFactory.IterateAsync(new RuleTrack(), Plan(), prompt =>
        {
            prompts.Add(prompt);
            return Task.FromResult(prompts.Count == 1 ? Red : Green);
        }, CancellationToken.None);
        Assert.Equal(2, prompts.Count);
        Assert.Contains("tester: 5000 expected 0, actual 495", prompts[1]);
        Assert.DoesNotContain("4999", prompts[1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FirstGreenStopsAndRepeatedRedExhaustsBudget(bool green)
    {
        int calls = 0;
        var run = SoftwareFactory.IterateAsync(new RuleTrack(), Plan(), _ =>
        {
            calls++;
            return Task.FromResult(green ? Green : Red);
        }, CancellationToken.None);
        if (green) await run;
        else await Assert.ThrowsAsync<InvalidDataException>(() => run);
        Assert.Equal(green ? 1 : 2, calls);
    }

    [Fact]
    public async Task CancellationPreventsDeveloperCall()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            SoftwareFactory.IterateAsync(new RuleTrack(), Plan(),
                _ => throw new InvalidOperationException("Unexpected turn"), new CancellationToken(true)));
    }
}
