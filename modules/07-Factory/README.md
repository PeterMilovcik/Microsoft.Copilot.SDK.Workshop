# 07 | Simple Agentic Software Development Factory (45 min)

## 07.1 | Ship a change without grading your own work

**Predict:** SHIP-50 makes shipping free starting at EUR 50. What should the checkout charge at 4999, 5000 and 5001 cents?

Build the handoff to an independent **Agentic Test Automation Factory**,
assess a candidate, and decide whether the evidence is good enough.
No Docker. The scripted exercise needs no account.

The old checkout charges 495 cents. Ticket SHIP-50 says free standard
shipping **starts at** EUR 50 after discounts. Domain: integer cents
0 through 100000 inclusive. Before running, record your expected charges
for 4999, 5000 and 5001. Which case distinguishes `>` from `>=`?
Use the .NET 10 SDK from the repository root. Press Enter to hold.

**Optional live run:** after [setup](../../LIVE.md), budget up to three logical
turns (may cost): tester, developer and possibly one repair. Press Enter for HOLD.

```powershell
.\run.ps1 07 -Live
```

```bash
bash run.sh 07 --live
```

Inspect the selected route, tester
handoff, actual candidate and both sets of observations. A valid plan
may include extra examples. If the first candidate is correct, expect
GREEN without a repair; if it fails, trace only the failed observations.
An invalid plan or candidate stops before evaluation. Never send private
inputs, retry automatically or relax the contracts to force a demo.

## 07.2 | Rehearse the release

In a key-free shell, run the baseline and scripted factory. A RED first attempt is intentional. **Press Enter for HOLD.**

```text
dotnet run --project src/Checkout -- 5000
dotnet run --project modules/07-Factory
```

The second command is also `.\run.ps1 07 -Scripted` or `bash run.sh 07 --scripted`.
`LOCAL` means a real Microsoft Copilot SDK 2.0.15 runtime
with a scripted loopback model. The fixtures reliably introduce a defect;
they are not a demonstration of AI reasoning. The host really executes and
checks the proposals. A live model may succeed first time or return bad data.

## 07.3 | Follow the two handoffs

Trace the test plan and the candidate rule to the runner. Does a missing report count as RED?

<details>
<summary>Check the repair boundary</summary>

Missing evidence stops the run. Only measured failures go back to the same developer, once. GREEN still needs a human decision.
</details>

Open [Program.cs](Program.cs) and follow `RunAsync`
in [SoftwareFactory.cs](../Factory/SoftwareFactory.cs). One client owns a runtime. The two sessions are not a
shared chat. Both use `Empty` and explicitly expose zero tools. The model
cannot edit this project, choose commands, approve itself or publish a change.

| Owner | Receives | Hands off |
|---|---|---|
| Product owner | Shipping requirement | `data/story.txt`, including units and bounds |
| Test Automation Factory | Story and `prompts/cases.txt`, **not** developer code | A test plan with 3-8 distinct cases, including the boundary trio |
| Instructor | Proposed test plan | Independent expectation review plus fixed checks at 0, 4999, 5000, 5001, 100000 |
| Developer | Story and `prompts/rule.txt` | A threshold and comparison, not executable code |
| Trusted host | Candidate and frozen tests | Actual charges from `Checkout.Shipping.Quote`, compared row by row |
| Developer on red | Original session and failed observations | One replacement candidate, no changes to tests |
| Human on green | Candidate and both sets of evidence | Hold or simulated approval |

## 07.4 | Freeze the test plan

Inside the Test Automation Factory, why check the tester's expected charges as well as the shape of the plan?

[TestAutomationFactory.DesignAsync](../Factory/TestAutomationFactory.cs) closes the tester session after review.
[Contracts](../Factory/Contracts.cs) rejects unknown, missing, duplicate or invalid fields. An allowed
operator is not necessarily the *correct* operator. The host owns the retry
budget, instructor probes and interpretation of results. It does not trust a
message that says "tests passed".

<details>
<summary>Who owns the oracle?</summary>

The instructor checks the proposed expectations against the story before development. The host keeps the reviewed plan and five independent probes.

Compare `DesignAsync` with `Assess`. Which uses the proposed cases, and
which receives actual charges from the runner? Find the check at each end
of the allowed domain.
</details>

## 07.5 | Read the failed rows

Compare `Handoff to host` with your predictions. Which observations trigger a replacement? How many rows run again?

<details>
<summary>Compare your local artifacts and observed rows</summary>

In the scripted run, both owners flag 5000 cents: expected 0, actual 495. Only failed rows go back. All eight checks run again.

The first local artifacts have these shapes:

```json
{"cases":[{"cents":4999,"expected":495},{"cents":5000,"expected":0},{"cents":5001,"expected":0}]}
```

```json
{"threshold":5000,"comparison":">"}
```

Look for this **subset** of the report:

```output
FAIL tester: 5000 expected 0, actual 495
FAIL instructor: 5000 expected 0, actual 495
Attempt 1: RED
Candidate 2: ShippingRule { Threshold = 5000, Comparison = >= }
PASS tester: 5000 expected 0, actual 0
PASS instructor: 5000 expected 0, actual 0
Attempt 2: GREEN
```

`SoftwareFactory.IterateAsync` returns only failed rows with the repair
instruction to the same developer. The scripted service requires the
boundary failure for the replacement; it does not send a prewritten success
report. The host runs all eight checks again. Three local inference requests:
one plan, one implementation, one repair. The production baseline remains
unchanged; the candidate applies to in-memory quotes only.
</details>

## 07.6 | Exhaust the repair budget

Work in pairs, **scripted only**. In `SoftwareFactory.cs`, replace the change parser call in the loop. Expect a nonzero exit by design.

```csharp
track.ParseChange("""{"threshold":5000,"comparison":">"}""")
```

One partner owns test integrity, the other owns development.
Predict the result of each change before running. Restore each edit afterward.

In [SoftwareFactory.cs](../Factory/SoftwareFactory.cs), inside the
loop temporarily replace `track.ParseChange(await develop(prompt))` with
the expression above. This is a
deliberate developer stub for the exercise only. Rerun 07:

```text
dotnet run --project modules/07-Factory
```

<details>
<summary>Count evaluations, not just model calls</summary>

Both attempts are red. The host stops after two evaluations, exits nonzero and never asks for release.

Inspect
`FirstGreenStopsAndRepeatedRedExhaustsBudget` for the automated counterpart.
</details>

Restore the original line before continuing.

## 07.7 | Can the tester bless a bug?

Run the two local protection tests. Predict where a wrong expectation stops and where a bad observation stops. Both tests should pass.

```text
dotnet test tests --filter "FullyQualifiedName~TesterCannotBless|FullyQualifiedName~IndependentChecks"
```

Read the setup in [FactoryTests.cs](../../tests/FactoryTests.cs).

<details>
<summary>Compare the two safeguards</summary>

A bad expectation stops development. A bad independent observation blocks release even when every generated test passes.

A proposed charge of 495 at 5000 conflicts with the requirement
and stops development before the developer runs. In the other test the
generated suite is green, but a bad independent observation at 100000 blocks
release. Green unit tests here mean the protections worked.
</details>

**Check your restoration.** Rerun scripted 07. Hand your partner the failed rows
only. Ask which session receives them, which checks must run again, and
whether a missing report is a failed business rule. Explain the difference
between an invalid artifact (stop before evaluation) and measured RED.

## 07.8 | Make the human decision

Review the exact candidate and both sets of evidence. Even on GREEN, why might you hold? **Enter means HOLD.**

Only the literal `RELEASE` at an interactive
prompt approves the **simulation**. Enter, other text and redirected input
hold. There is no deployment. A malformed plan, incomplete report, timeout
or infrastructure failure is not an invitation for the agent to try a
different command.

<details>
<summary>Check your release decision</summary>

Exit 0 means the lesson completed, not that you approved release. Even an interactive approval is a simulation. Nothing deploys.
</details>

Discuss why separate sessions do not guarantee independent reasoning when
they use the same model. Which instructor test would catch a special case
outside the generated suite? How would you bind a real approval to a
specific immutable artifact and test run? For another product, change the
story, domain types and trusted oracle first, then adapt prompts and
fixtures. Keep evidence and approvals outside the model.

**Optional transfer assignment:** a new ticket makes shipping free **only
above** EUR 60. Implement the actual handoff in [09](../09-Transfer/README.md)
without changing fixtures. The old plan is no longer sufficient. Compare
both sets of observations on the new boundary. This is a separate lab,
not another edit to `RequirementTests.cs`.

Optional [08](../08-Docker/README.md) changes artifact and execution boundaries,
not the factory workflow. The [hybrid extension](../../HYBRID.md) assigns
different provider/model profiles and isolated runtimes to the two roles.
