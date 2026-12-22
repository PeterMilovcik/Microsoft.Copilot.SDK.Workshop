# 03 | One tool, two decisions (20 min)

**Goal:** let the model request a lookup without giving it arbitrary access.
After [setup](../../LIVE.md), try `.\run.ps1 03 -Live` or `bash run.sh 03 --live`
(up to two logical turns). Check the route, one decision, one invocation,
one authorized read and `Matched read_ticket`. A model can omit the call
or ask for the wrong ID. A plausible summary cannot pass these checks.
Live runs do not print the tool-backed answer.

**Scripted path:** run `.\run.ps1 03 -Scripted`, `bash run.sh 03 --scripted`
or `dotnet run --project modules/03-Tools`.

Expect an out-of-scope refusal, before/after tool hooks, one `approve once`,
Paper Kite and 5000. Two local inference requests surround **one real host
callback**. The runtime adds the tool result to the conversation. The initial `SHIP-51`
probe is made directly by the host to demonstrate the separate business rule.

Inspect [TicketDesk.cs](../Common/TicketDesk.cs):

* `CopilotTool.DefineTool` defines the callable contract. `Definitions`
  supplies the delegate, `AvailableTools` exposes only `custom:read_ticket`.
* `OnRequest` grants one named custom operation only when managed approval is
  not required. Other requests are denied. Experimental RPC decision types
  are scoped to this handler. A tool-turn limit does not authorize a call.
* The handler binds the store and allowed ticket in host state. The caller
  cannot select a tenant, filesystem path or command. Hooks show operation
  names, not raw arguments, tokens or full results.

**Exercise:** predict the three counters for each failure. Run separately;
both commands intentionally exit 1. Check `$LASTEXITCODE` or Bash `echo $?`.

```text
dotnet run --project modules/03-Tools -- --deny
dotnet run --project modules/03-Tools -- --wrong-scope
```

<details>
<summary>Hint and counter key</summary>

`--deny` rejects at the permission callback; `--wrong-scope` binds the desk
to SHIP-51 while the scripted call is still for SHIP-50. The direct probe is
not a delegate invocation.

| Run | Permission decisions | Handler calls | Authorized reads |
|---|---:|---:|---:|
| `--deny` | 1 | 0 | 0 |
| `--wrong-scope` | 1 | 1 | 0 |
| Normal | 1 | 1 | 1 |

A pre-tool hook does not prove execution. Even a technical completion can
return a business refusal. The normal run checks both authorization and a
matching `ToolCallId` on start and successful completion. `MaxToolTurns = 2`
allows a model request and a follow-up, not a grant for two operations.
</details>

Rerun scripted to restore success. Both negative flags are scripted only.
Find the correlation check in `TicketDesk.VerifiedAsync`.

**Debrief:** a prompt is not an ACL. For writes, enforce tenant, ownership,
allowed state transitions and idempotency inside the host. A tool approval is
not a release approval. Next: [resume](../04-Resume/README.md).
