# 05 | Two stores, one warmed runtime (15 min)

**Goal:** distinguish a store's application permissions from an SDK session,
an inference credential and a storage boundary. After [setup](../../LIVE.md)
try `.\run.ps1 05 -Live` or `bash run.sh 05 --live` **only** if concurrent
usage is authorized (two sessions, at most four logical turns). Expect
two verified store-specific lookups. Missing store evidence fails even if
the answer sounds convincing. This is one inference profile, not two users.

**Scripted path and edit:** `.\run.ps1 05 -Scripted`, `bash run.sh 05 --scripted`
or `dotnet run --project modules/05-Tenants`.

One `CopilotClient` starts once; `Task.WhenAll` opens two sessions with different
`TicketDesk` instances. Both receive the same ticket ID, but only their own
store appears in the response. Expect North and South in either order, distinct
session IDs and four local requests. Interleaved hooks are normal. Review
`Program.cs`: the host binds `store`, never a model argument.

**Exercise:** deliberately attach the North desk to both sessions by replacing
`new TicketDesk(store, "SHIP-50")` with `new TicketDesk("North", "SHIP-50")`.
Run locally. **Hint:** correct session IDs do not fix a wrongly scoped delegate.
**Solution:** the South check fails. Restore `store` to bind a fresh authorized
desk for each session. A response check detects this example, not every data leak.

**Debrief: three different boundaries**

* Store identity here is a synthetic host-side association. There are no GitHub
  users in scripted inference. A live Copilot profile uses one existing sign-in; it does **not**
  give North and South separate GitHub principals.
* In a service authenticate the caller, authorize the tenant/session association,
  then supply that principal's `SessionGitHubOptions.Token` or experimental
  `TokenProvider` on create **and** resume. Never take a credential or owner from
  a prompt, trust a session ID as a password, or put tokens in history.
* The lab uses separate session journals in a single temporary runtime home.
  This is not a custom `SessionFs`. For remote storage configure the client's
  `SessionFs` and a per-session `State.CreateSessionFsProvider` backed by an
  authorized namespace. Resolve unopened sessions to the same backing store.
  Apply quotas and retention. Storage callbacks do not isolate host tools or
  make arbitrary code safe. [10](../10-Depth/README.md) runs an in-memory
  provider; remote storage and multiple GitHub identities remain conceptual.

Continue to [06](../06-Contracts/README.md).
