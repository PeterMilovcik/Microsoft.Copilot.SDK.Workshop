# 01 | From a story to a turn (20 min)

## 01.1 | Send the shipping story

Run one scripted turn in a key-free shell. Find the client, the session and the request. Does the answer preserve the units?

```powershell
.\run.ps1 01 -Scripted
```

```bash
bash run.sh 01 --scripted
```

Direct equivalent: `dotnet run --project modules/01-FirstTurn`.

**Optional live run:** after [setup](../../LIVE.md), allow one logical turn (may cost).

```powershell
.\run.ps1 01 -Live
```

```bash
bash run.sh 01 --live
```

Check the route, a nonempty
summary and whether it gets the threshold and units right. Do not require
specific prose. Copilot uses the authenticated catalog; the other real
routes register the selected provider and wire ID in `ProviderProfile.cs`.

<details>
<summary>Check the scripted trace</summary>

Expect `LOCAL`, a summary including 5000, one model start and one loopback
request. A model start is not a new session.
</details>

Open `Program.cs` and [Lab.cs](../Common/Lab.cs). Follow the calls:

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

## 01.2 | Ask again in the same session

**Scripted edit:** add a follow-up in the same session. Predict the user and assistant event counts in the journal.

After the last `Console.WriteLine`
in `Program.cs`, inside the lambda just before `});`, ask a second question
and count both sides of the conversation with `await session.GetEventsAsync(ct)`.
Use `[follow-up] Which examples should I test?` as the second prompt. Predict
the user and assistant counts. Run 01 locally; undo your addition afterward.

<details>
<summary>Hint: keep the same session</summary>

Reuse the session. `Lab.AskAsync` wraps the SDK send with a deadline, an abort handler and a nonempty-answer check.
</details>

<details>
<summary>Runnable solution and counts</summary>

Expect `2 user, 2 assistant` and two loopback requests. The earlier print is sampled before the second send.

```csharp
var next = await Lab.AskAsync(session, "[follow-up] Which examples should I test?", ct);
var journal = await session.GetEventsAsync(ct);
Console.WriteLine($"Follow-up: {next}");
Console.WriteLine($"Journal: {journal.OfType<UserMessageEvent>().Count()} user, " +
    $"{journal.OfType<AssistantMessageEvent>().Count()} assistant");
```

Expect a suggestion to check the threshold and its neighbors. History proves continuity, not reasoning by the fixture.
</details>

## 01.3 | What does the fixture understand?

Change the wording, then the prompt marker. Scripted only: the unknown marker should cause an intentional local 400.

In `prompts/brief.txt`, add "Answer in two bullets" while keeping
`[brief]`. Rerun. Temporarily replace `[brief]` with `[other]` and rerun.
Wording alone does not influence `ScriptedModel.Reply`; the unknown marker
should fail with a local 400, not call a live model. Restore the original
prompt. Restore the entire exercise and rebuild before a live run.

**Debrief:** protocol success does not prove the answer or policy correct.
Copilot routing uses a catalog ID and the runtime's existing authorization;
an OpenAI-compatible service needs its own endpoint, capabilities, model
mapping and credential policy. A loopback placeholder is not a real API key.
Next: [events](../02-Events/README.md).
