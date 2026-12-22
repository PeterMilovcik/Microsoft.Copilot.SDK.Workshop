using System.Text.Json;
using Workshop.DockerLab;
using Workshop.Factory;

namespace Workshop.Tests;

public class DockerContractTests
{
    private static readonly CodeTrack Track = new();
    private static string Artifact(string source) => JsonSerializer.Serialize(new { source });
    private const string Checks = "static void Tests() { Check(4999,495); Check(5000,0); Check(5001,0); }";
    private const string Good = "static bool Free(int cents) => cents >= 5000;";
    private const string Report = "T:4999:495:495:PASS\nT:5000:0:0:PASS\nT:5001:0:0:PASS\n" +
        "I:0:495:495:PASS\nI:4999:495:495:PASS\nI:5000:0:0:PASS\nI:5001:0:0:PASS\nI:100000:0:0:PASS\nEND\n";

    [Theory]
    [InlineData("static void Tests() { }")]
    [InlineData("static void Tests() { Check(5000,0); }")]
    [InlineData("static void Tests() { Console.WriteLine(\"PASS\"); }")]
    [InlineData(Checks + " static void Other() {}")]
    [InlineData(Checks + "\n// unexpected text")]
    public void RejectsUnreviewableTestsBeforeDocker(string source) =>
        Assert.Throws<InvalidDataException>(() => Track.ParseTests(Artifact(source)));

    [Theory]
    [InlineData("static bool Free(int cents) => true;")]
    [InlineData("static bool Free(int cents) => cents >= 05000;")]
    [InlineData("static bool Free(int cents) => cents >= 100001;")]
    [InlineData(Good + "\n#error unexpected")]
    public void RejectsUnreviewableImplementationBeforeDocker(string source) =>
        Assert.Throws<InvalidDataException>(() => Track.ParseChange(Artifact(source)));

    [Fact]
    public void RequiresCompleteOrderedEvidenceConsistentWithReviewedSource()
    {
        var change = Track.ParseChange(Artifact(Good));
        var plan = Track.ParseTests(Artifact(Checks));
        Assert.True(TestAutomationFactory.Assess(plan, CodeTrack.Decode(Report, change, plan)).Green);
        foreach (string invalid in new[] { "", "PASS\n", Report[18..], Report + "PASS\n",
            Report.Replace("I:0:", "I:1:"), Report.Replace("T:5000:0:0:PASS", "T:5000:0:495:PASS") })
            Assert.Throws<InvalidDataException>(() => CodeTrack.Decode(invalid, change, plan));
        var strict = Track.ParseChange(Artifact(Good.Replace(">=", ">")));
        Assert.Throws<InvalidDataException>(() => CodeTrack.Decode(Report, strict, plan));
    }

    [Fact]
    public async Task RejectsDifferentSourceAtPointOfUse()
    {
        var change = Track.ParseChange(Artifact(Good));
        var plan = Track.ParseTests(Artifact(Checks));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Track.ExerciseAsync(change with { Source = Good.Replace(">=", ">") }, plan, CancellationToken.None));
    }
}
