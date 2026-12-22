# 07 | Simple Agentic Software Development Factory (45 min)

**Mission:** ship a change to a tiny checkout without letting the developer
grade its own work. Build the handoff to an independent **Agentic Test
Automation Factory**, assess a candidate, and decide whether the evidence
is good enough. No Docker. The scripted exercise needs no account.

## 1. Predict the result (5 min)

The old checkout charges 495 cents. Ticket SHIP-50 says free standard
shipping **starts at** EUR 50 after discounts. Domain: integer cents
0 through 100000 inclusive. Before running, record your expected charges
for 4999, 5000 and 5001. Which case distinguishes `>` from `>=`?
Use the .NET 10 SDK from the repository root. Press Enter to hold.

**Live first:** after [setup](../../LIVE.md), use `.\run.ps1 07 -Live`
or `bash run.sh 07 --live`. Budget up to three logical turns: tester,
developer and possibly one repair. Inspect the selected route, tester
handoff, actual candidate and both sets of observations. A valid plan
may include extra examples. If the first candidate is correct, expect
GREEN without a repair; if it fails, trace only the failed observations.
An invalid plan or candidate stops before evaluation. Never send private
inputs, retry automatically or relax the contracts to force a demo.

**Scripted rehearsal:** to repeat the failure path without model access,
or after the live run, use a key-free terminal:

```text
dotnet run --project src/Checkout -- 5000
dotnet run --project modules/07-Factory
```

The second command is also `.\run.ps1 07 -Scripted` or `bash run.sh 07 --scripted`.
`LOCAL` means a real Microsoft Copilot SDK 2.0.15 runtime
with a scripted loopback model. The fixtures reliably introduce a defect;
they are not a demonstration of AI reasoning. The host really executes and
checks the proposals. A live model may succeed first time or return bad data.

## 2. Follow the handoff (10 min)

Open `modules/07-Factory/Program.cs` and follow `SoftwareFactory.RunAsync`
in `modules/Factory`. One client owns a runtime. The two sessions are not a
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

`TestAutomationFactory.DesignAsync` closes the tester session after review.
`Contracts` rejects unknown, missing, duplicate or invalid fields. An allowed
operator is not necessarily the *correct* operator. The host owns the retry
budget, instructor probes and interpretation of results. It does not trust a
message that says "tests passed".

## 3. Read the evidence (10 min)

Compare the `Handoff to host` line with your predictions. Mark which
observations trigger a replacement and count how many rows run again.

<details>
<summary>Compare your local artifacts and observed rows</summary>

The first local artifacts have these shapes:

```json
{"cases":[{"cents":4999,"expected":495},{"cents":5000,"expected":0},{"cents":5001,"expected":0}]}
```

```json
{"threshold":5000,"comparison":">"}
```

Look for this **subset** of the report:

```text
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

## 4. Break the contract deliberately (15 min)

Work in pairs, **scripted only**. One partner owns test integrity, the other owns development.
Predict the result of each change before running. Restore each edit afterward.

**A. No real fix.** In `modules/Factory/SoftwareFactory.cs`, inside the
loop temporarily replace `track.ParseChange(await develop(prompt))` with
`track.ParseChange("""{"threshold":5000,"comparison":">"}""")`. This is a
deliberate developer stub for the exercise only. Rerun 07.

**Hint:** count evaluations, not just model calls. **Solution:** both attempts
are red. The host stops after two evaluations, exits nonzero and never asks
for release. Restore the original line. Inspect
`FirstGreenStopsAndRepeatedRedExhaustsBudget` for the automated counterpart.

**B. A tester blesses the bug.** Run these focused tests and read their setup
in `tests/FactoryTests.cs`:

```text
dotnet test tests --filter "FullyQualifiedName~TesterCannotBless|FullyQualifiedName~IndependentChecks"
```

**Hint:** distinguish a wrong expectation from a wrong observation.
**Solution:** a proposed charge of 495 at 5000 conflicts with the requirement
and stops development before the developer runs. In the other test the
generated suite is green, but a bad independent observation at 100000 blocks
release. Green unit tests here mean the protections worked.

**C. Check your restoration.** Rerun 07. Hand your partner the failed rows
only. Ask which session receives them, which checks must run again, and
whether a missing report is a failed business rule. Explain the difference
between an invalid artifact (stop before evaluation) and measured RED.

## 5. Decide and debrief (5 min)

Review the exact candidate, charges at the boundary, both sets of checks
and remaining uncertainty. Only the literal `RELEASE` at an interactive
prompt approves the **simulation**. Enter, other text and redirected input
hold. There is no deployment. A malformed plan, incomplete report, timeout
or infrastructure failure is not an invitation for the agent to try a
different command.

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
