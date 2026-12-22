# 02 | Streaming without double-printing (15 min)

**Goal:** measure time to first content, distinguish partial UI from a final
artifact and cancel a bounded turn. With [setup](../../LIVE.md) and a
streaming-capable model, run `.\run.ps1 02 -Live` or `bash run.sh 02 --live`
(one logical turn). Look for a completed answer and actual nonempty text
fragments. A final answer without deltas is not evidence of streaming.

**Scripted path and all edits:** run `.\run.ps1 02 -Scripted`,
`bash run.sh 02 --scripted` or `dotnet run --project modules/02-Events`.

Expect a first-delta latency, the sentence once and a positive delta count.
Do not compare timings or delta counts across machines or providers. Deltas
are text fragments, not tokens for invoicing. The final length comes from
the completed response, not by treating the last fragment as the answer.

Trace `Events.Streaming`, `session.On<AssistantMessageDeltaEvent>` and
`session.On<SessionErrorEvent>` before the send. Dispose subscriptions so a
later turn does not print twice. The host limits the turn to 30 seconds,
links Ctrl+C and separately bounds `AbortAsync` cleanup. Never execute
partial JSON, stream credentials or log complete prompts by default.

**Exercise:** predict which output disappears. Set `Streaming = false` in
`Program.cs` and rerun. The sentence must still appear **once** with zero
deltas: `if (deltas == 0)` displays the complete response. Restore `true`.
Now cancel a request that has actually reached the local endpoint:

```text
dotnet run --project modules/02-Events -- --recover
```

**Hint:** follow `Task.WhenAny` and the local `[stall]` signal, then inspect
`Lab.AskAsync`. **Expected:** receipt, `Cancelling in flight`, `AbortAsync
acknowledged`, a new session, one complete answer and two requests in total.
The failed attempt is not a completed answer. `AbortAsync` gets a **fresh**
three-second deadline because the original token has already been cancelled.
Recovery here is deliberate and local, not an automatic retry of a live action.

**Stretch:** replace `timeout.CancelAfter(...)` with `timeout.Cancel()` in the
normal path. Run 02 without flags. This time no request need reach the model:
expect a nonzero exit and no `Completed:`. Restore the 30-second deadline.

**Debrief:** in a real UI record request ID, elapsed time, stop reason and
authorized usage metrics rather than payloads. A timeout doesn't undo an
external side effect. Where would you enforce idempotency before retrying?
Next: [tools](../03-Tools/README.md).
