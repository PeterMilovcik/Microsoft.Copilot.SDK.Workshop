# 03 | One tool, two decisions (20 min)

## 03.1 | Give the model one lookup

Let the model ask for a ticket without granting arbitrary access. Trace one scripted lookup from request to read.

```powershell
.\run.ps1 03 -Scripted
```

```bash
bash run.sh 03 --scripted
```

Or run `dotnet run --project modules/03-Tools`. Look for the route,
the permission decision, the handler call and the authorized read.

<details>
<summary>Check the normal run</summary>

**1 decision, 1 handler call, 1 authorized read.** Match the start and successful completion of `read_ticket` by `ToolCallId`.

Expect an out-of-scope refusal, before/after tool hooks, one `approve once`,
Paper Kite and 5000. Two local inference requests surround **one real host
callback**. The runtime adds the tool result to the conversation. The initial `SHIP-51`
probe is made directly by the host to demonstrate the separate business rule.
</details>

**Optional live run:** after [setup](../../LIVE.md), allow up to two logical
turns (may cost). A model can omit the call or ask for the wrong ID. A plausible
summary cannot pass the checks. Live runs do not print the tool-backed answer.

```powershell
.\run.ps1 03 -Live
```

```bash
bash run.sh 03 --live
```

Inspect [TicketDesk.cs](../Common/TicketDesk.cs):

* `CopilotTool.DefineTool` defines the callable contract. `Definitions`
  supplies the delegate, `AvailableTools` exposes only `custom:read_ticket`.
* `OnRequest` grants one named custom operation only when managed approval is
  not required. Other requests are denied. Experimental RPC decision types
  are scoped to this handler. A tool-turn limit does not authorize a call.
* The handler binds the store and allowed ticket in host state. The caller
  cannot select a tenant, filesystem path or command. Hooks show operation
  names, not raw arguments, tokens or full results.

## 03.2 | Can an approved tool call still return no data?

**Predict** the decisions, handler calls and authorized reads. Scripted only. **Exit 1 is intentional.**

```text
dotnet run --project modules/03-Tools -- --wrong-scope
```

Check `$LASTEXITCODE` in PowerShell or `echo $?` in Bash immediately afterward.
Compare your prediction with the counters, not the model's wording.

<details>
<summary>Hint: follow the two decisions</summary>

`OnRequest` decides whether the operation may run. What does `ReadTicket` decide about the requested ticket?
</details>

<details>
<summary>Reveal the counters</summary>

**1 decision, 1 handler call, 0 authorized reads.** Approval lets the handler run. The desk is bound to SHIP-51, but the scripted request asks for SHIP-50.

The direct host probe is not a delegate invocation. `VerifiedAsync` requires an
authorized read, so this run fails even if the tool technically completes.
A pre-tool hook alone does not prove execution.
</details>

## 03.3 | Stop the call one gate earlier

**Predict** which counter changes if permission is denied. Scripted only. **Exit 1 is intentional.**

```text
dotnet run --project modules/03-Tools -- --deny
```

<details>
<summary>Compare all three runs</summary>

**1 decision, 0 handler calls, 0 authorized reads.** The permission callback rejects the operation before the handler runs.

| Run | Permission decisions | Handler calls | Authorized reads |
|---|---:|---:|---:|
| `--deny` | 1 | 0 | 0 |
| `--wrong-scope` | 1 | 1 | 0 |
| Normal | 1 | 1 | 1 |

`MaxToolTurns = 2`
allows a model request and a follow-up, not a grant for two operations.
</details>

**Recover:** rerun scripted without either negative flag. Find the correlation
check in `TicketDesk.VerifiedAsync`. Require `Matched read_ticket` and exit 0.

```text
dotnet run --project modules/03-Tools
```

**Debrief:** a prompt is not an ACL. For writes, enforce tenant, ownership,
allowed state transitions and idempotency inside the host. A tool approval is
not a release approval. Next: [resume](../04-Resume/README.md).
