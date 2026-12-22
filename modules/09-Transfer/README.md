# 09 | Independent assignment: policy SHIP-60 (30 min)

## 09.1 | Switch to SHIP-60

Free shipping now starts **only above** EUR 60. Predict 5999, 6000 and 6001. Scripted only: the starter intentionally exits 1.

```text
dotnet run --project modules/09-Transfer -- --practice
```

Adapt the .NET checkout factory to a new acceptance boundary.
This is a local coding assignment, not an edit to a scripted answer. Use
the .NET 10 SDK from the workshop root. No account, live model or Docker.

Paper Kite charges 495 cents for standard shipping. Make shipping free
**only above EUR 60 after discounts**. Input is an integer subtotal in
cents from 0 through 100000. See [the new story](../../data/above60.txt). Write the expected
charges for 5999, 6000 and 6001. How does this differ from making EUR 60
the *inclusive* minimum in the isolated 06 unit exercise?

The starter intentionally exits 1 after `Handoff to host` and `Practice:
wire the developer`. Compare your predictions with the **actual parsed
tester artifact**. The tester has its own real SDK session. It sees the
new story, not developer code. `RuleTrack(Story.Above60)` selects that
story, required coverage and independent checks. `Instructor.Review` rejects
a stale plan or wrong expectations **before** a developer runs.

## 09.2 | Wire the developer

Replace only the practice branch's final `throw`. Reuse the frozen plan, send each prompt to one developer, and review only after GREEN.

Open [Program.cs](Program.cs). Leave the no-argument solution path
alone. Replace **only** the last `throw` in the practice branch:

1. Create a new developer session on `client` with an explicit empty tool
   list. Use `lab.Configure` to keep routing local. Dispose the session.
2. Pass the existing `track`, reviewed `plan`, a prompt-to-answer function
   and `ct` to `SoftwareFactory.IterateAsync`. The function must send each
   supplied prompt to **the same developer session**. Do not reconstruct the
   tests or the repair message yourself.
3. Only after successful evaluation, call `SoftwareFactory.ReviewAsync`.
   Rerun **with `--practice`**, inspect both owners' observations, press
   Enter for HOLD and check the exit code (`$LASTEXITCODE` or `echo $?`).

Do not call the entire factory again: it would ask a second tester for a
different plan. Do not change fixtures, prompts, checks or the gate.
`Lab`, `RuleTrack` and both factories are workshop helpers. SDK types here
include `CreateSessionOptions` and `CopilotSession`; `CreateSessionAsync`
opens a role's history, and `Lab.AskAsync` wraps its `SendAndWaitAsync`.

<details>
<summary>Hint: where to look</summary>

Read [SoftwareFactory.cs](../Factory/SoftwareFactory.cs) for the delegate signature. Capture `developer` and `ct` in a lambda.

[TestAutomationFactory.cs](../Factory/TestAutomationFactory.cs) separates plan design and actual
assessment. A lambda can capture `developer` and `ct` without changing the
request or granting tools.
</details>

<details>
<summary>Solution for the practice branch</summary>

Configure an empty tool list, await the developer session, pass `Lab.AskAsync` through a lambda to `IterateAsync`, then call `ReviewAsync`.

```csharp
var options = lab.Configure(new CreateSessionOptions { Tools = new() { AvailableTools = [] } });
await using var developer = await client.CreateSessionAsync(options, ct);
await SoftwareFactory.IterateAsync(track, plan, prompt => Lab.AskAsync(developer, prompt, ct), ct);
await SoftwareFactory.ReviewAsync(ct);
```

The trainer's local proposal initially interprets the new minimum as
inclusive. The replacement fixture is selected only after the measured
6000-cent failure reaches this session. Neither fixture understands prose.
The actual .NET checkout, not the fixture, determines the charges.
</details>

## 09.3 | Audit your handoff

Compare your practice run with the scripted reference. Keep fixtures unchanged. Press Enter for HOLD.

```powershell
.\run.ps1 09
```

```bash
bash run.sh 09
```

Or use `dotnet run --project modules/09-Transfer` **without** `--practice`.
Compare it with your own run. Then run:

```text
dotnet test tests --filter "FullyQualifiedName~FactoryHandoff|FullyQualifiedName~TransferRejects"
```

These tests inspect returned plans, candidate operators and thresholds,
the actual local requests to both roles and failure-only feedback, and
reject stale SHIP-50 and incorrect inclusive plans. They test the shared
components, **not** the code you wrote in `Program.cs`.

<details>
<summary>Assessment key: require all of this in your own practice run</summary>

The exact 6000-cent cart still costs 495 to ship. Expect one handoff, one repair, eight green observations, then HOLD.

* One handoff: `5999 -> 495, 6000 -> 495, 6001 -> 0`. Instructor checks
  include both endpoints of the domain as well as the boundary trio.
* First candidate `>= 6000`. Both tester and instructor observe
  `6000 expected 495, actual 0`. Only evaluated failures trigger RED.
* One repair, `> 6000`. The same three tester and five instructor rows
  pass; `6000 expected 495, actual 495`. No changed expectations.
* Three local requests total: one test plan, one candidate, one repair.
  GREEN, then an interactive human gate, HOLD and exit 0. A missing gate,
  repeated tester, hard-coded decision or stale story is not a pass.
</details>

Restore the starter `throw` after comparing your work. **Debrief:** design
a different policy, such as a returns window. Who defines units and
endpoints? Which stale cases must be rejected? Which checks remain outside
the developer's control, and what evidence can authorize a human review?
