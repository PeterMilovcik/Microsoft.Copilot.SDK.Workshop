# 04 | Resume after the runtime exits (20 min)

## 04.1 | What survives a runtime restart?

Run scripted. Find the old exchange in a new process. Who checks ownership before the session is reopened?

```powershell
.\run.ps1 04 -Scripted
```

```bash
bash run.sh 04 --scripted
```

Or use `dotnet run --project modules/04-Resume`.

**Optional live run:** after [setup](../../LIVE.md) with a tool-capable route,
allow **up to three** logical turns (may cost): the first
brief is capped at one and the resumed lookup at two. Require the
wrong-owner rejection, recovered exchange and exactly one fresh authorized
read, not identical prose. `lab.Configure` reapplies the selected provider
and credential binding on resume; history is not an authentication cache.

```powershell
.\run.ps1 04 -Live
```

```bash
bash run.sh 04 --live
```

<details>
<summary>Trace ownership and recovery</summary>

The host checks ownership. `GetEventsAsync` recovers history before the second send. The resumed lookup needs a new handler.

The first runtime produces a brief, then the session and client leave their
`await using` scope. A fresh stdio child reopens the same ID in the same
dedicated home. **Before that**, the host's `OwnedSession.For` denies
`Other store` and resolves the ID for `Paper Kite`. This is an application
check, not authentication by the runtime. `GetEventsAsync` verifies the original user prompt and an
assistant event **before** the second send. Expect `Cold resume`, fresh
permission and hook messages, a successful lookup and three local requests.
</details>

## 04.2 | Resume without the tool

Scripted only. Remove the tool binding on resume, not the journal. Expect a deliberate failure. What still works?

Replace the `resume` assignment in `Program.cs` with:

```csharp
var resume = new ResumeSessionOptions
{
    Tools = new() { AvailableTools = [] },
    Execution = new() { MaxToolTurns = 2 }
};
```

Run locally.

```text
dotnet run --project modules/04-Resume
```

<details>
<summary>Hint and result</summary>

The journal is recovered, but the scripted lookup reports `Tool 'read_ticket' does not exist`. The read-count check fails.

Keep the same two-turn budget as `TicketDesk.Attach`;
otherwise the default one-turn limit can mask the missing binding.
</details>

**Recover:** restore
`desk.Attach(new ResumeSessionOptions())`. The new handler instance must
record exactly one read when you rerun. Do not grant all tools to fix a missing handler.

**Debrief:** treat a resume as a new authorization decision. Resolve the
session ID against the authenticated tenant, then reapply tools, callbacks,
hooks, identity, provider routing and policy. History can contain sensitive
data. Retain, protect and delete it deliberately. This lab removes its
temporary storage on normal exit; a second invocation is a new exercise.
For a different storage owner see [10](../10-Depth/README.md).
Take a ten-minute break and restore edits. Next: [tenants](../05-Tenants/README.md).
