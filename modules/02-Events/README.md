# 02 | Streaming without double-printing (15 min)

## 02.1 | Print the answer just once

Run scripted. Measure time to first content and count deltas. Which event gives you the complete answer?

```powershell
.\run.ps1 02 -Scripted
```

```bash
bash run.sh 02 --scripted
```

Or use `dotnet run --project modules/02-Events`.

**Optional live run:** with [setup](../../LIVE.md) and a
streaming-capable model, allow one logical turn (may cost).

```powershell
.\run.ps1 02 -Live
```

```bash
bash run.sh 02 --live
```

Look for a completed answer and actual nonempty text
fragments. A final answer without deltas is not evidence of streaming.

<details>
<summary>Check the scripted stream</summary>

Expect a first-delta latency, the sentence once and a positive delta count. Use the completed response, not the last fragment.

Do not compare timings or delta counts across machines or providers. Deltas
are text fragments, not tokens for invoicing. The final length comes from
the completed response.
</details>

Trace `Events.Streaming`, `session.On<AssistantMessageDeltaEvent>` and
`session.On<SessionErrorEvent>` before the send. Dispose subscriptions so a
later turn does not print twice. The host limits the turn to 30 seconds,
links Ctrl+C and separately bounds `AbortAsync` cleanup. Never execute
partial JSON, stream credentials or log complete prompts by default.

## 02.2 | Turn streaming off

Set `Streaming = false` in `Program.cs` and rerun scripted. What should disappear, and what should stay?

```text
dotnet run --project modules/02-Events
```

<details>
<summary>Check the fallback</summary>

The sentence still appears **once** with zero deltas: `if (deltas == 0)` displays the complete response.
</details>

Restore `true` before continuing.

## 02.3 | Cancel a turn in flight

Scripted only. Cancel after receipt, wait for abort, then start fresh. The cancellation is intentional; recovery should succeed.

```text
dotnet run --project modules/02-Events -- --recover
```

<details>
<summary>Hint and recovery trace</summary>

Follow `Task.WhenAny` and `[stall]`. Expect an acknowledged abort, a fresh session and one complete answer across two requests.

Inspect `Lab.AskAsync`. Look for receipt, `Cancelling in flight`, `AbortAsync
acknowledged`, a new session, one complete answer and two requests in total.
The failed attempt is not a completed answer. `AbortAsync` gets a **fresh**
three-second deadline because the original token has already been cancelled.
Recovery here is deliberate and local, not an automatic retry of a live action.
</details>

**Stretch (intentional nonzero exit):** replace `timeout.CancelAfter(...)` with `timeout.Cancel()` in the
normal path. Run 02 without flags. This time no request need reach the model:
expect a nonzero exit and no `Completed:`. Restore the 30-second deadline.

**Debrief:** in a real UI record request ID, elapsed time, stop reason and
authorized usage metrics rather than payloads. A timeout doesn't undo an
external side effect. Where would you enforce idempotency before retrying?
Next: [tools](../03-Tools/README.md).
