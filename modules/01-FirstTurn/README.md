# 01 | From a story to a turn (20 min)

**Goal:** separate the client/runtime lifetime, session configuration and a
single request. After [setup](../../LIVE.md), run `.\run.ps1 01 -Live`
or `bash run.sh 01 --live` (one logical turn). Check the route, a nonempty
summary and whether it gets the threshold and units right. Do not require
specific prose. Copilot uses the authenticated catalog; the other real
routes register the selected provider and wire ID in `ProviderProfile.cs`.

**Scripted path and edits:** use a key-free shell. From the root run
`.\run.ps1 01 -Scripted`, `bash run.sh 01 --scripted` or
`dotnet run --project modules/01-FirstTurn`.

Expect `LOCAL`, a summary including 5000, one model start and one loopback
request. Open `Program.cs` and [Lab.cs](../Common/Lab.cs). Follow the calls:

1. The host allocates a fresh runtime home and starts the local provider.
   `NewClient()` chooses `Empty`, spawned stdio and no local ambient auth.
2. `Configure` explicitly disables CAPI locally, maps `shipping-fixture`
   to `classroom` and sets `completions`. Provider connection, model ID and
   selected session model are different settings. No keys are required.
3. `CreateSessionAsync` receives `AvailableTools = []`. `SendAndWaitAsync`
   sends [brief](../../prompts/brief.txt) plus the [story](../../data/story.txt).
   A nonempty final answer is required. Disposal runs session before client.

`Lab.NewClient`, `Configure` and `AskAsync` are workshop helpers, not SDK
methods. `CopilotClient`, `CreateSessionAsync`, `SendAndWaitAsync` and the
typed journal events are SDK APIs.

**Code exercise:** keep the same session. After the last `Console.WriteLine`
in `Program.cs`, inside the lambda just before `});`, ask a second question
and count both sides of the conversation with `await session.GetEventsAsync(ct)`.
Use `[follow-up] Which examples should I test?` as the second prompt. Predict
the user and assistant counts. Run 01 locally; undo your addition afterward.

<details>
<summary>Hint and runnable solution</summary>

Do not create another client or session. `Lab.AskAsync` wraps the same SDK
send with a deadline, an abort handler and a nonempty-answer check.

```csharp
var next = await Lab.AskAsync(session, "[follow-up] Which examples should I test?", ct);
var journal = await session.GetEventsAsync(ct);
Console.WriteLine($"Follow-up: {next}");
Console.WriteLine($"Journal: {journal.OfType<UserMessageEvent>().Count()} user, " +
    $"{journal.OfType<AssistantMessageEvent>().Count()} assistant");
```

Expect a suggestion to check the threshold and its neighbors, `2 user, 2
assistant` and two loopback requests. The earlier print is sampled **before**
the second send. History proves continuity, not reasoning by the fixture.
</details>

**Stretch:** in `prompts/brief.txt`, add "Answer in two bullets" while keeping
`[brief]`. Rerun. Temporarily replace `[brief]` with `[other]` and rerun.
Wording alone does not influence `ScriptedModel.Reply`; the unknown marker
should fail with a local 400, not call a live model. Restore the original
prompt. Restore the entire exercise and rebuild before a live run.

**Debrief:** protocol success does not prove the answer or policy correct.
Copilot routing uses a catalog ID and the runtime's existing authorization;
an OpenAI-compatible service needs its own endpoint, capabilities, model
mapping and credential policy. A loopback placeholder is not a real API key.
Next: [events](../02-Events/README.md).
