# Paper Kite | Microsoft Copilot SDK 2.0

## Start | Build an agentic software factory in C#

Turn one shipping ticket into a tested checkout change. Two agents propose the work. Your code measures it. **You decide whether to release.**

### The three-hour route

Start with a runtime ping. Finish with an independent **Agentic Test Automation Factory**, a developer session, a real checkout and a human decision. No Docker or model account required for the core.

| Time | At the workbench |
|---|---|
| 00:00-00:45 | [00 Runtime](../modules/00-Preflight/README.md), [01 First turn](../modules/01-FirstTurn/README.md) and [02 Events](../modules/02-Events/README.md). Watch a conversation take shape. |
| 00:45-01:25 | [03 Tools](../modules/03-Tools/README.md) and [04 Resume](../modules/04-Resume/README.md). Decide what a session can do and recover. |
| 01:25-01:35 | Break. Restore edits and compare notes. |
| 01:35-02:15 | [05 Tenants](../modules/05-Tenants/README.md) and [06 Contracts](../modules/06-Contracts/README.md). Scope access and measure a rule. |
| 02:15-03:00 | [07 Factory](../modules/07-Factory/README.md). Separate testing from development, observe evidence and make the call. |

**Beyond the core:** [08 Docker](../modules/08-Docker/README.md) runs constrained C# in containers. [09 Transfer](../modules/09-Transfer/README.md) and [10 SDK depth](../modules/10-Depth/README.md) are scripted only. [Hybrid 07](../HYBRID.md) compares two model routes.

### Follow along

Use **Find** or `/` to join a checkpoint by ID. In Present, use the arrow keys to move, Space to reveal and F for fullscreen. Switch back to Learn at the same checkpoint for the full exercise. Progress stays in this browser. Commands are for your own terminal; this guide runs nothing on your behalf.

## Setup | Get the workshop source

Install Git, the **.NET 10 SDK** and PowerShell 7 or Bash. Clone once in a writable folder. Already have a copy? Open its root instead.

```text
git clone https://github.com/PeterMilovcik/Microsoft.Copilot.SDK.Workshop.git
cd Microsoft.Copilot.SDK.Workshop
```

Without Git, [download the source ZIP](https://github.com/PeterMilovcik/Microsoft.Copilot.SDK.Workshop/archive/refs/heads/main.zip), extract it and open the folder containing `Workshop.slnx` in your terminal. Stay in this folder for the lab commands. You do not need Node.js to take the workshop.

## Build | Check the native runtime

In a key-free terminal at the workshop root, build once and check the runtime. No model or account is needed.

```text
dotnet --version
dotnet build Workshop.slnx
dotnet run --no-build --project modules/00-Preflight
```

Use an editable copy of the repository and basic C#, JSON and async/await. The first build needs nuget.org and the matching native SDK bundle from GitHub. No separate CLI is needed for scripted runs.

<details>
<summary>Check readiness</summary>

Look for `10.0.x`, a successful build and `In-process ping OK`. This does not test a model. A newer major alone is not enough.
</details>

### Choose your route

**Scripted** is repeatable and account-free. A loopback service plays fixed replies. Sessions, tool calls, validation and checkout behavior are real. A `LOCAL` label in scripted runs is not local AI. Use a key-free shell for all edits and fault exercises.

**Live** is optional for 00-08. Use [provider setup and budgets](../LIVE.md) only with authorization. Copilot, cloud APIs and real local models all require explicit live flags. A local server can use significant resources; cloud calls may cost money. Only send synthetic data. No automatic fallback.

Choose one lab at a time. Restore edits before moving on; rebuild in a key-free shell before using live mode again. The site never collects credentials.

## Story | A promise to Paper Kite shoppers

**SHIP-50**. Standard shipping costs 495 cents. Make it free starting at EUR 50 after discounts. Which cart tells you if the boundary counts?

Work in whole cents from 0 through 100000. Read [the ticket](../data/story.txt) and inspect [the checkout](../src/Checkout/Shipping.cs). Write your own answer for each cart before seeing any model output.

| Subtotal after discounts | Your expected shipping charge |
|---|---|
| 4999 cents | ? |
| 5000 cents | ? |
| 5001 cents | ? |

The host must check a proposed change against independent examples. A well-formed response is not proof. Keep your predictions until 06 and 07.

## Break | Take ten minutes

Restore your exercise edits. Compare notes: what survives a restart, and what must the host authorize again?

Rejoin at [05 Tenants](../modules/05-Tenants/README.md). The modules run independently. If you missed a step, jump directly to its number later. Rebuild restored code in a key-free shell before the next live run.

## SDK | Who owns what?

Trace one turn from your host through the runtime and back. Separate Microsoft Copilot SDK 2.0 APIs from the workshop helpers.

| Layer | Responsibility |
|---|---|
| .NET host | Authorize the caller, bind tools, validate artifacts, run independent checks, ask the human. |
| `CopilotClient` | Start and stop the native runtime. In-process avoids a child; spawned stdio separates lifetimes. Neither is a sandbox. |
| `CreateSessionAsync` / `ResumeSessionAsync` | Configure history, tools, routing and callbacks on each binding. An ID is not permission. |
| `Empty` and `Tools.AvailableTools` | Choose capabilities explicitly, including `[]` for no tools. Not isolation. |
| `SendAndWaitAsync`, `On<T>`, `GetEventsAsync` | Send a turn, observe typed events and inspect the journal. Deltas are not a finished artifact. |
| Inference | Copilot, a named connection or [the scripted endpoint](../modules/Common/ScriptedModel.cs). A provider does not decide pass or fail. |

[Lab](../modules/Common/Lab.cs), [TicketDesk](../modules/Common/TicketDesk.cs) and both factories are workshop code. [ProviderProfile](../modules/Common/ProviderProfile.cs) defines routing. This workshop pins Microsoft.Copilot.SDK 2.0.15. Some named provider and RPC types remain experimental (`MCPSDK001`). See the [versioned .NET reference](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/dotnet/README.md).

## CLI | Commands at a glance

Run one command at a time from the root. Use a key-free shell for scripted runs, builds and tests. Live is always an explicit spending decision.

### Scripted protocol check

```powershell
.\run.ps1 00 -Probe
```

```bash
bash run.sh 00 --probe
```

### One lab at a time

Replace `01` with the chosen number. 08 needs approved Docker, even scripted. 09 and 10 are scripted only. Use the checkpoint instructions for failure flags.

```powershell
.\run.ps1 01 -Scripted
```

```bash
bash run.sh 01 --scripted
```

### Live, only after setup

Review [provider limits and safety](../LIVE.md) first. This example uses one real turn and may cost money. A real local model also uses live mode.

```powershell
.\run.ps1 01 -Live
```

```bash
bash run.sh 01 --live
```

### Local verification

Restore edits first. `-Advanced` adds the two-route scenario and 09-10. Use Docker verification only as described in [08](../modules/08-Docker/README.md).

```text
dotnet test tests
pwsh -File ./verify.ps1
```

## Help | Get unstuck

Start with the first missing signal. A planned negative exercise is not an infrastructure incident. Never relax a check to make the lab pass.

### Build or ping fails

Check `dotnet --list-sdks` for a stable 10.0 SDK, your current directory, native platform support, disk space and access to nuget.org and GitHub releases. A ping failure happens before inference. Restore edits and rebuild in a key-free terminal.

### No model, wrong route or missing capability

Use the original shell for [provider selection](../LIVE.md). Check the ID, approved base, deployment, wire format and trust binding without printing secrets. Stop on failed probes. For repeatability choose scripted mode explicitly in another key-free shell. After a timeout check outstanding effects before retrying.

### Unexpected nonzero exit

Check `$LASTEXITCODE` or `echo $?` immediately. [03](../modules/03-Tools/README.md) deliberately fails with `--deny` or `--wrong-scope`. The [09](../modules/09-Transfer/README.md) starter deliberately fails with `--practice`. Undo temporary edits and run the normal scripted path to recover. A fixture 400 can mean a missing prompt marker.

### The gate never opens

Missing rows, invalid output, a second RED or a broken runner stop the factory. Only a measured first RED permits one repair. For [08](../modules/08-Docker/README.md), check the approved Linux engine and pinned image; never substitute host compilation. A successful lesson can still end on HOLD.
