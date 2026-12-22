using Microsoft.Copilot;
using Workshop.Factory;

namespace Workshop.Tests;

public class RuntimeTests
{
    [Fact]
    public void BusinessAuthorizationRunsInsideTheTool()
    {
        var desk = new TicketDesk("North", "SHIP-50");
        Assert.DoesNotContain("North", desk.ReadTicket("OTHER"));
        Assert.Equal(0, desk.Reads);
        Assert.Contains("North", desk.ReadTicket("SHIP-50"));
        Assert.Equal(1, desk.Reads);
    }

    [Fact]
    public async Task ScriptedInferenceUsesRealJournalAndReboundCallbacks()
    {
        int exit = await Lab.RunAsync([], async (lab, ct) =>
        {
            string id;
            var prompt = Lab.Prompt("brief");
            await using (var client = lab.NewClient())
            {
                var options = new CreateSessionOptions { Tools = new() { AvailableTools = [] } };
                await using var first = await client.CreateSessionAsync(lab.Configure(options), ct);
                id = first.SessionId;
                Assert.Contains("5000", await Lab.AskAsync(first, prompt, ct));
            }
            await using var restarted = lab.NewClient();
            var desk = new TicketDesk("North", "SHIP-50");
            var resume = desk.Attach(new ResumeSessionOptions());
            await using var next = await restarted.ResumeSessionAsync(id, lab.Configure(resume), ct);
            Assert.Contains((await next.GetEventsAsync(ct)).OfType<UserMessageEvent>(), e => e.Data.Content == prompt);
            Assert.Contains("North", await Lab.AskAsync(next, Lab.Read("lookup"), ct));
            Assert.True(await desk.VerifiedAsync(next, ct));
        });
        Assert.Equal(0, exit);
    }

    [Theory]
    [InlineData(Story.Ship50, 5000, 0, 495, ">", ">=")]
    [InlineData(Story.Above60, 6000, 495, 0, ">=", ">")]
    public async Task FactoryHandoff(Story story, int boundary, int expected, int firstActual,
        string wrong, string corrected)
    {
        int exit = await Lab.RunAsync([], async (lab, ct) =>
        {
            await using var client = lab.NewClient();
            ITrack track = new RuleTrack(story);
            var plan = await TestAutomationFactory.DesignAsync(client, lab, track, ct);
            Assert.Equal([new Check(boundary - 1, 495), new Check(boundary, expected), new Check(boundary + 1, 0)], plan.Cases);
            var options = new CreateSessionOptions { Tools = new() { AvailableTools = [] } };
            await using var developer = await client.CreateSessionAsync(lab.Configure(options), ct);
            var artifacts = new List<Candidate>();
            await SoftwareFactory.IterateAsync(track, plan, async p =>
            {
                var artifact = await Lab.AskAsync(developer, p, ct);
                artifacts.Add(track.ParseChange(artifact));
                return artifact;
            }, ct);
            Assert.Equal([wrong, corrected], artifacts.Select(a => a.Rule.Comparison));
            Assert.All(artifacts, a => Assert.Equal(boundary, a.Rule.Threshold));
            var prompts = (await developer.GetEventsAsync(ct)).OfType<UserMessageEvent>().Select(e => e.Data.Content).ToList();
            Assert.Equal(2, prompts.Count);
            string source = story == Story.Ship50 ? "story" : "above60";
            var wire = lab.LocalRequests;
            Assert.Equal(3, wire.Count);
            Assert.All(wire, request => Assert.Empty(request.Tools));
            Assert.Contains(Lab.Prompt("cases", source), wire[0].User);
            Assert.DoesNotContain("[rule]", wire[0].User);
            Assert.Equal(Lab.Prompt("rule", source), prompts[0]);
            Assert.Contains(prompts[0], wire[1].User);
            Assert.DoesNotContain("[cases]", wire[1].User);
            Assert.Contains($"tester: {boundary} expected {expected}, actual {firstActual}", prompts[1]);
            Assert.Contains($"instructor: {boundary} expected {expected}, actual {firstActual}", wire[2].User);
            Assert.DoesNotContain("PASS", wire[2].User);
        });
        Assert.Equal(0, exit);
    }

    [Fact]
    public void SessionOwnershipIsRequiredBeforeResume()
    {
        var journal = new OwnedSession("North", "session");
        Assert.Throws<UnauthorizedAccessException>(() => journal.For("South"));
        Assert.Equal("session", journal.For("North"));
    }
}
