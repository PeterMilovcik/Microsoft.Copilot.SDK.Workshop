# Microsoft Copilot SDK 2.0 workshop

**[Open the participant field guide and presentation view](https://petermilovcik.github.io/Microsoft.Copilot.SDK.Workshop/)** · [Get the source and set up](https://petermilovcik.github.io/Microsoft.Copilot.SDK.Workshop/#Setup)

**Build a Simple Agentic Software Development Factory in C#**, with an independent
**Agentic Test Automation Factory**. Start with one native runtime ping. Finish
with two agents, a real checkout, at most one repair and a human release
decision. The only agent library is **Microsoft.Copilot.SDK
2.0.15** (`Microsoft.Copilot`). No previous agent experience required.

**Core: 3 hours including a break, no Docker.** Learn with a real model
you are authorized to use: GitHub Copilot, Microsoft Foundry/Azure OpenAI,
OpenAI, Anthropic API, Gemini (experimental), Ollama, LM Studio, Foundry
Local or a trusted compatible gateway. **No model access?** The same core
works with scripted inference, no account or subscription. Bring basic C#,
JSON, async/await and a terminal. The story and all inputs are synthetic.

Use the [Paper Kite field guide](site/guide.md) and numbered module READMEs
offline or [build and preview the participant site](site/README.md) locally.
The same checkpoint headings, commands and answers drive Learn and Present.

## Before class: build once and choose a route

Install the **.NET 10 SDK** (not just the runtime) on a platform supported by
the SDK's native runtime. Use PowerShell 7 or Bash. If you don't have a
workshop copy yet, use Git from a folder where you can create one:

```text
git clone https://github.com/PeterMilovcik/Microsoft.Copilot.SDK.Workshop.git
cd Microsoft.Copilot.SDK.Workshop
```

From the repository root, in a shell without keys:

```text
dotnet --version
dotnet build Workshop.slnx
dotnet run --no-build --project modules/00-Preflight
```

Expect `10.0.x` and `In-process ping OK`. The first build needs nuget.org and
access to the SDK's matching native release on GitHub. `global.json` selects
a stable 10.0 feature band; a newer major alone is insufficient. There is no
separate CLI install for the scripted labs. Allow space for native assets in
each build output.

**Recommended: a real model.** Read [provider setup and cost limits](LIVE.md).
Choose once in a fresh shell, using **only non-secret preferences**. For
Copilot choose `copilot` and an enabled model ID, or `list` for discovery
and repeat setup with an ID. Cloud APIs need separate credentials; Claude
Code login is not an Anthropic API key. No login or model installation is
performed. Setup itself sends no model prompts.

| Step | PowerShell 7 | Bash |
|---|---|---|
| Interactive selection | `.\setup.ps1` | `source ./setup.sh` |
| Probe selected model (up to 3 logical turns, may cost) | `.\run.ps1 00 -Live` | `bash run.sh 00 --live` |
| First real turn (1 more) | `.\run.ps1 01 -Live` | `bash run.sh 01 --live` |
| Continue 02-07, one lab at a time | `.\run.ps1 02 -Live` | `bash run.sh 02 --live` |

Use the probe to decide which labs to run live. Do not run all labs
unattended. Live launchers use the last Debug build; after an edit, rebuild
with `dotnet build Workshop.slnx` in a shell **without keys**. The selection
lasts only in the original shell. The live flag is required on each run.

**Reproducible alternative:** `.\run.ps1 00 -Probe` or `bash run.sh 00 --probe`
checks the scripted model. Use `.\run.ps1 01 -Scripted` or `bash run.sh 01 --scripted`
and continue by number. Omitted flags also stay scripted (00 just pings).
Expect `LOCAL`, a sentence mentioning 5000 and one loopback request in 01.
Use this path for edits, failure demonstrations and recovery. Scripted
launches rebuild. `dotnet test tests` and `pwsh -File ./verify.ps1` exercise
only local fixtures; `-Advanced` adds the two-route factory and 09-10.

Open each linked guide. Every module is an independent console project.
Use an editable copy and undo your exercise edits before moving on.
See the [facilitator guide](FACILITATOR.md) for checkpoints and recovery.

| Lab | Min | What you will observe |
|---|---:|---|
| [00 Runtime preflight](modules/00-Preflight/README.md) | 10 | The v2 default in-process transport, no inference |
| [01 First turn](modules/01-FirstTurn/README.md) | 20 | Add a second prompt and inspect the same session's journal |
| [02 Events](modules/02-Events/README.md) | 15 | Deltas, in-flight cancellation, abort and fresh-session recovery |
| [03 Tools](modules/03-Tools/README.md) | 20 | Contrast permission denial, business denial and a successful lookup |
| [04 Cold resume](modules/04-Resume/README.md) | 20 | A second process recovers history and gets fresh callbacks |
| Break / recovery | 10 | Restore edits or restart from any numbered module |
| [05 Tenants](modules/05-Tenants/README.md) | 15 | Two simultaneous store sessions on one runtime |
| [06 Contracts](modules/06-Contracts/README.md) | 25 | Compare a candidate with the story; change a requirement yourself |
| [07 Factory A](modules/07-Factory/README.md) | 45 | Hand off tests, run, repair once, retest and review |
| [08 Factory B](modules/08-Docker/README.md) | +45 | Same handoff, real C# methods and tests, Docker only |
| [09 Transfer assignment](modules/09-Transfer/README.md) | +30 | Wire the factory for a different policy, no fixture edits |
| [10 SDK depth](modules/10-Depth/README.md) | +40 | Selected agents, stdio MCP, model routes, metrics and SessionFs |
| [Hybrid 07](HYBRID.md) | +20 | Different tester and developer routes, unchanged evidence and gate |

## The ticket: SHIP-50

The Paper Kite store currently charges 495 cents. **Free standard shipping
starts at EUR 50.00 after discounts.** Inputs are integer cents from 0 to
100000. Before running 06 or 07, write the required shipping charge for
**4999, 5000 and 5001 cents**. Which example tells you whether the boundary
itself qualifies? Now identify who can decide whether a change is correct:

```text
Host reads the story
  +--> Test Automation Factory (tester session) --> reviewed, fixed test plan
  +--> Development Factory (developer session) --> candidate
                     ^                                 |
                     |  failures, once                 v
                     +--------------------- trusted runner + instructor probes
                                                       |
                                               all green only
                                                       v
                                               human decision
```

Run `.\run.ps1 07 -Live` or `bash run.sh 07 --live` with a suitable profile,
or substitute `-Scripted` / `--scripted`. Compare the handoff and both sources
of evidence to your prediction. The [lab's answer key](modules/07-Factory/README.md)
shows the expected rows after you try it. Press Enter to **HOLD**.
Only typing `RELEASE` interactively approves the simulation; redirected input
always holds. Nothing is deployed, committed or written into the checkout.
Exit zero means the lesson ran, not that a release was approved. Invalid
artifacts, missing evidence, exhausted repairs or infrastructure errors stop
the run with a nonzero exit; there is no fallback to a fabricated success.

In **A**, a validated rule changes the behavior of the real
[Checkout](src/Checkout/Shipping.cs) function in memory. Test cases are data
exercised by the host. In **B**, the two sessions instead supply constrained
C# `Free` and `Tests` methods. Both compilation and execution occur inside a
fresh, restricted container per attempt. The host never builds generated files.
See [08](modules/08-Docker/README.md) for the exact image pull, trust model
and limits before running `pwsh -File ./verify.ps1 -Docker`.

## What is real and what is scripted?

* **Live 00-08** use your chosen route, including **real local AI** when
  selecting a local server. 00 without flags just calls `ForInProcess`
  and `PingAsync`. 09 and 10 are deliberately scripted only.
* **01-10 default** use the real SDK and bundled Rust runtime. Only inference
  is simulated. A small [loopback server](modules/Common/ScriptedModel.cs)
  returns deterministic OpenAI-compatible responses, including tool calls and
  streaming. It selects fixtures by prompt markers and repair evidence, not
  by understanding language. It never decides pass/fail. The runtime manages
  the actual tool protocol, sessions, events and journal. Docker runs real
  code even when inference is scripted.
* **Live is opt-in.** It can consume quota, produce invalid output or get the
  change right first time. No automatic fallback. Only use synthetic inputs,
  including edits to `prompts/` and `data/`. Local fixtures are not a model
  quality evaluation.

## Why these v2 choices?

Read [Lab.cs](modules/Common/Lab.cs) beside each short `Program.cs`.

```text
Your .NET host: authorizes the caller, owns tools, validation and release
  CopilotClient ---> native runtime (in-process ping, stdio child for turns)
                      |-- session A: ID + journal + allowlist + callbacks
                      |-- session B: different history and capabilities
                      +-- inference: Copilot OR named BYOK/local OR scripted
  SDK events/results <--- inspect evidence; only trusted host code acts
```

`Lab`, `TicketDesk` and both factories are workshop code. `CopilotClient`,
`CreateSessionAsync`, `ResumeSessionAsync`, `SendAndWaitAsync`, `On<T>` and
`GetEventsAsync` are SDK APIs. The SDK manages turns, not your release policy.
`Empty` chooses capabilities, **not** process isolation. Create and resume
always supply `Tools.AvailableTools`, including `[]`. The turn labs own
spawned stdio runtimes for replacement child environments locally and an
actual restart in 04. Only the Copilot profile enables signed-in Copilot
API routing. [ProviderProfile](modules/Common/ProviderProfile.cs) maps a
selected model to a native named connection for other real providers.
Scripted inference uses a loopback `completions` connection. Application-owned
temporary homes are removed on normal exit; journal durability is demonstrated
across processes within 04 and 10, not promised across workshop invocations.

In-process reduces process overhead; stdio separates lifetimes. **Neither is
a sandbox.** Share a warmed runtime for lightweight, scoped interactions.
Move untrusted compilation to an execution boundary. Session IDs, tenant
authorization, inference identity and storage are distinct. 05 uses synthetic
host-bound identities, not separate GitHub accounts or custom session storage.
10 demonstrates app-owned in-memory `SessionFs`, not durable service storage.
Production token rotation and remote persistence are design extensions.
Named provider configuration and some generated RPC types (including
permission decisions and model metadata) are experimental in this pinned
version. The source marks these narrow `MCPSDK001` sites; don't suppress
warnings globally. The package version and wire protocol version differ.

## Reuse this for another use case

1. Write a measurable story with units, limits and a boundary. Start with
   [09](modules/09-Transfer/README.md): a strict threshold, a separate
   tester, a rejected stale plan and a new instructor oracle.
2. Replace the checkout and contract with your smallest permitted change.
   Keep independent acceptance examples and a negative case. Decide what
   must be authorized by the host rather than left to the model.
3. Give the tester requirements, not the implementation. Freeze the test
   artifact, run both sets of checks and return measured failures. Keep
   infrastructure errors out of the repair loop. Set time and turn budgets.
4. Update prompts, fixtures and assertions separately. Verify red and green
   locally before a small live evaluation. If generated code is needed,
   reassess isolation rather than broadening a tool or running it locally.

**Sources:** [Microsoft's architecture announcement](https://commandline.microsoft.com/microsoft-copilot-sdk-2-0-github/),
[SDK 2.0.15 .NET reference](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/dotnet/README.md),
[Versioned BYOK and model routing](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/docs/auth/byok.md),
[v2 migration and tradeoffs](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/docs/v2-breaking-changes.md),
[in-process hosting](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/docs/setup/in-process-runtime.md),
[NuGet package](https://www.nuget.org/packages/Microsoft.Copilot.SDK/2.0.15).
