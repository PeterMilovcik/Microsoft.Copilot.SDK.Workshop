# 04 | Resume after the runtime exits (20 min)

**Goal:** distinguish a durable journal from live process state. After
[setup](../../LIVE.md), run `.\run.ps1 04 -Live` or `bash run.sh 04 --live`
with a tool-capable route. Allow **up to three** logical turns: the first
brief is capped at one and the resumed lookup at two. Require the
wrong-owner rejection, recovered exchange and exactly one fresh authorized
read, not identical prose. `lab.Configure` reapplies the selected provider
and credential binding on resume; history is not an authentication cache.

**Scripted path and edit:** `.\run.ps1 04 -Scripted`, `bash run.sh 04 --scripted`
or `dotnet run --project modules/04-Resume`.

The first runtime produces a brief, then the session and client leave their
`await using` scope. A fresh stdio child reopens the same ID in the same
dedicated home. **Before that**, the host's `OwnedSession.For` denies
`Other store` and resolves the ID for `Paper Kite`. This is an application
check, not authentication by the runtime. `GetEventsAsync` verifies the original user prompt and an
assistant event **before** the second send. Expect `Cold resume`, fresh
permission and hook messages, a successful lookup and three local requests.

**Exercise:** replace the `resume` assignment with:

```csharp
var resume = new ResumeSessionOptions
{
    Tools = new() { AvailableTools = [] },
    Execution = new() { MaxToolTurns = 2 }
};
```

Run locally. **Hint:** keep the same two-turn budget as `TicketDesk.Attach`;
otherwise the default one-turn limit can mask the missing binding.
**Solution:** the journal is recovered, but the scripted lookup reports
`Tool 'read_ticket' does not exist` and the read-count check fails. Restore
`desk.Attach(new ResumeSessionOptions())`. The new handler instance must
record exactly one read. Do not grant all tools to fix a missing handler.

**Debrief:** treat a resume as a new authorization decision. Resolve the
session ID against the authenticated tenant, then reapply tools, callbacks,
hooks, identity, provider routing and policy. History can contain sensitive
data. Retain, protect and delete it deliberately. This lab removes its
temporary storage on normal exit; a second invocation is a new exercise.
For a different storage owner see [10](../10-Depth/README.md).
Next: [tenants](../05-Tenants/README.md).
