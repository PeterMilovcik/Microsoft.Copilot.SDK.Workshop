# Teaching guide | Microsoft Copilot SDK 2.0 software factory

**Outcome:** learners can choose a runtime boundary, design a scoped tool,
resume safely, separate agent roles and judge a change using executable
evidence. Teach one ticket: Paper Kite charges 495 cents for shipping; make
it free starting at EUR 50 after discounts. Amounts are integer cents.
The local teaching defect is `>` instead of `>=`. Do not reveal it until
the class predicts charges at 4999, 5000 and 5001.

## Before class

1. Use a supported .NET 10 machine with PowerShell 7 or Bash. From the
   workshop root check `dotnet --version` reports `10.0.x`. Build while
   online (`dotnet build Workshop.slnx`). The repository uses only the
   public NuGet feed; the package also acquires its paired native release.
   Budget disk space for repeated native outputs. Do not substitute an
   arbitrary executable or mix package and runtime versions.
2. Run `pwsh -File ./verify.ps1`. It builds, tests, then checks 00-07
   noninteractively, with no live inference. Deliberately piped `RELEASE`
   must **not** authorize the simulation. Without PowerShell, run
   `dotnet test tests` and `bash run.sh 00` through `bash run.sh 07`. Keep a
   clean source copy for resets. Rehearse the exact student network policy
   (loopback, a child process and writable temporary storage are needed).
   For a disconnected classroom prebuild and rehearse with
   `dotnet run --no-build --project modules/07-Factory`. Changes need a
   rebuild; if restored already, `dotnet build --no-restore` avoids restore.
3. `pwsh -File ./verify.ps1 -Advanced` adds the two-endpoint scripted
   factory, 09 and 10. Check that the
   trusted stdio MCP child can start `dotnet` via PATH. Keep a local baseline
   transcript for discussion, never present it as a live call.
4. Optional B requires an approved local Linux Docker context. Pre-pull the
   exact SDK image below, then run `pwsh -File ./verify.ps1 -Docker`.
   Without Docker, end at 07. Never run model-generated C# on the host.

```text
docker pull mcr.microsoft.com/dotnet/sdk@sha256:1c547a334138af68cb39bc40ac7cb312d805818994691ac7bd4548340947a0fa
```

**Model setup is prework.** Have participants use `.\setup.ps1` or
`source ./setup.sh` after building. Use `LIVE.md` to choose Copilot,
an approved API or an already available local model. No shared keys,
credential exports on slides or changes to login. Use a fresh shell and
synthetic prompts. An existing Claude Code subscription does not supply
API authorization. Have each pair record only route, deltas, valid JSON
and matched tool completion from `.\run.ps1 00 -Live` / `bash run.sh 00 --live`.
The probe uses up to three logical turns; budget up to 15 more for one
unchanged run of 01-07. 05 opens two simultaneous sessions. These are not
billing or transport counters. Do not automate live runs or repeated retries.

If funds or access are limited, demonstrate the live probe and 07 once,
then use scripted mode for practice. A real local model is still **live**.
For unavailable signals switch explicitly to `-Scripted` / `--scripted`,
not another provider. Preserve task markers. No account is required for
the complete scripted path. 09-10 and deliberate defects are scripted.

## Run of show (180 minutes, optional labs separate)

At each checkpoint ask for a prediction, run the module by number
(`.\run.ps1 03 -Live` or `bash run.sh 03 --live` if authorized), inspect
`Program.cs`, then let pairs change one thing in scripted mode. Restore
and rebuild the original before switching back. A live model can propose
different cases, be correct on the first attempt, omit a tool or fail
validation. Grade the evidence, not agreement with a transcript.

| Elapsed | Lab and prompt | Evidence to collect |
|---|---|---|
| 0-10 | 00: Does a ping require inference? | In-process ping; no session |
| 10-30 | 01: Can two sends share history? | Learner adds second send, sees 2 user and 2 assistant events |
| 30-45 | 02: Can a fragment authorize an action? | One final sentence with streaming off; `--recover` aborts a received request |
| 45-65 | 03: Why is permission insufficient? | Decisions/calls/reads: 1/0/0 denied, 1/1/0 out of scope, 1/1/1 allowed |
| 65-85 | 04: What survives a process restart? | Wrong owner denied before resume; journal returns, handler must be rebound |
| 85-95 | Break / recovery | Restore previous edits; late joiners can start directly at 05 |
| 95-110 | 05: Is a store name a credential? | One runtime, distinct session IDs, scoped responses |
| 110-135 | 06: Can valid JSON violate the story? | Red at 5999 when moving the requirement to EUR 60 |
| 135-180 | 07: Who owns the release oracle? | Assess the live handoff; replay scripted RED, repair, GREEN and HOLD |
| +45 | 08: Where does generated code run? | Actual C# methods and strict complete container evidence |
| +30 | 09: Did the new ticket reach both roles? | Independent coded handoff and frozen SHIP-60 plan |
| +40 | 10: What does a session actually receive? | Selected role, wire model, tester-only MCP and recovered SessionFs |
| +20 | Hybrid 07: what crosses the boundary? | One tested route per role, no shared callback or test mutation |

Keep the break and final 45 minutes. If setup slips, skip stretch edits
(00 transport swap, 01 marker, 02 pre-cancel), demonstrate 05 as a group,
and retain the second-send coding exercise and partner handoff. This is a
proposed schedule, not a timed human pilot. Pilot on student hardware:
measure cold restore separately, time unaided edits and recovery, note
where pairs need hints, and check that both partners can explain HOLD.

**High-value contrasts:** v2 defaults to a native in-process runtime.
The turn labs choose spawned stdio to replace the child environment
and demonstrate an actual restart. Neither is a sandbox. `Empty` with an
explicit tool list is a capability choice, not tenant authorization. A
`TicketDesk` captures a synthetic store; this is not per-user GitHub
authentication or a `SessionFs` provider. A real service must authenticate
the caller, validate ownership before resume, rebind short-lived identity
and callbacks, and partition durable storage. Separate sessions reduce
context leakage, not correlated errors from using the same model.

## Capstone facilitation

Assign partners **tester** and **developer**. Give both the story, not each
other's solution. The tester produces 3-8 distinct cases; the host requires
4999, 5000 and 5001 and reviews the expected shipping charges. Instructor
checks independently include 0 and 100000. The developer proposes a bounded
rule. The host exercises it against the same plan, returns measured failures
only and allows at most one replacement. Inspect actual rows, not a summary
from the model. The first local implementation charges 495 at 5000 instead
of zero. The second charges zero. Eight checks run on each attempt with
the standard three-case fixture. A live model may be correct on attempt one.

Press Enter for HOLD. Only interactive `RELEASE` simulates approval. Nothing
deploys. Have learners explain why a passing generated suite cannot overrule
a red instructor probe and why infrastructure errors are not repair prompts.

**Hybrid assessment:** `HYBRID.md` runs 07 with two separate runtime homes.
The tester sees requirements only. The developer receives no plan, just
the story and at most one failed-row report. Require an explanation of
the two trust decisions and why neither model authorizes release. Use
`.\run.ps1 07 -HybridScripted` or `bash run.sh 07 --hybrid-scripted`
without accounts. Two different providers can still make the same mistake.

**Independent assessment (09):** give only `data/above60.txt` and the starter
first. Ask for the charges before opening the solution. Run the learner's
`dotnet run --project modules/09-Transfer -- --practice`, not just the
reference. Inspect the diff: separate no-tool developer session, the actual
reviewed tester plan passed unchanged to `IterateAsync`, same developer
session for feedback, `ReviewAsync` only after green. No fixture, oracle or
gate edits. Expect 5999/6000/6001 -> 495/495/0, both owners red at 6000,
then both green on the same eight checks, three requests, HOLD. Reject a
hard-coded answer or a claim based only on passing reference tests. Ask
why SHIP-50 cases and an inclusive threshold no longer suffice. For transfer
beyond shipping, request a new domain type, boundary, independent oracle,
denied operation and human stop condition.

## Troubleshooting and evaluation

| Symptom | Response |
|---|---|
| SDK not selected, restore or native load error | Check `dotnet --list-sdks`, OS/architecture and access to nuget.org and GitHub releases. Clear unintended runtime path overrides in the launch environment; retry 00. |
| 00 works, 01 fails locally | Check loopback policy, original task markers and the complete paired stdio bundle. Do not switch to live to hide an error. |
| Live model unavailable or sign-in missing | Run metadata-only `list` for Copilot or a local model. Check existing account context, explicit deployment, wire format, matching endpoint trust or local server port. Do not copy tokens or change sign-in. |
| Live tool absent, invalid JSON or first proposal already green | Stop on missing evidence or invalid data. Do not manufacture RED. Accept one-shot green after review. Deliberately rerun **local** 03/07 to teach the expected branch. |
| Cancellation or abort failure | Discard the session, check for unfinished effects, and run local 02 `--recover` from a clean start. A failure is not a refund or rollback. |
| 03/04 fails or no callbacks | Check the exact `custom:read_ticket` list, handler binding, ticket scope, fresh identity and the same journal home for both processes. |
| Unexpected factory rejection | Restore the intended story, prompt markers and acceptance values. Distinguish a bad plan or absent evidence from a legitimate red result. |
| Docker/image/timeout error | Confirm Linux engine, pinned digest, memory limits and trusted context. Stop at A if unavailable; no host execution fallback. |
| 10 stops before a turn | Verify trusted `dotnet` on PATH, child process policy, unchanged `Selected`, MCP aliases and `ReadOnly` permission. Do not broaden the allowlist. |

For a pass, ask each learner to demonstrate one role-specific denial,
one requirement change with red then green evidence, and one reason to
withhold release despite plausible model output. For an advanced pass,
identify the precise stdin, compilation and report-validation boundaries
and explain why containers alone do not make arbitrary generated code safe.
