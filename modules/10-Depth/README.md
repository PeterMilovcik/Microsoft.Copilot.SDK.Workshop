# 10 | Inspect the SDK boundary (40 min, optional)

## 10.1 | Observe a selected agent

Scripted only. Find the tester and developer sessions. Did an agent delegate work, or did the host select both roles?

```powershell
.\run.ps1 10
```

```bash
bash run.sh 10
```

From the workshop root use .NET 10 with `dotnet` on PATH. No account, separate
MCP installation, Docker or live inference. Direct equivalent:

```text
dotnet run --project modules/10-Depth
```

The lab starts a trusted local child for MCP and runs four loopback
inference requests across three sessions. Only the model is simulated.
Make **one edit at a time** under `modules/10-Depth`, rerun and undo it
before the next section. Each negative experiment should exit nonzero.

In [Roles.cs](Roles.cs), `Agents.Definitions` supplies two `CustomAgentConfig`
prompts. `Agents.Selected` picks the **root** agent for each independent
session. The host, not an agent, starts both sessions. The tester and
developer are not subagents sharing a conversation. The lab checks
`session.Rpc.Agent.GetCurrentAsync(ct)` and the selected prompt marker in
the system/developer message received by the local model. Neither check
depends on the assistant claiming to be a tester.

**Try:** set `Selected = "developer"` for both. Predict which check stops
first.

<details>
<summary>Check the role</summary>

`Wrong selected agent for tester` occurs before the first
send. Restore `Selected = role`. Different prompts are not authorization.
</details>

## 10.2 | Trace the tester-only MCP tool

In the scripted story server, change the allowed ticket to SHIP-51. Expect an intentional failure. Does permission guarantee a result?

The host adds `McpStdioServerConfig` only for the tester. The SDK launches
the already-built module with `--story-server`. [StoryServer.cs](StoryServer.cs) is a tiny
trusted, line-oriented JSON-RPC fixture, not a production MCP framework.
It exposes only `read_story`, checks the exact SHIP-50 argument and returns
the fixed classroom story, never an arbitrary path. It has no write tool.
Stdio is a transport, **not** a sandbox. Trust the binary and PATH first.

Trace the same operation through the pinned SDK:

| Layer | Identifier or check |
|---|---|
| Server key and server tool filter | `stories`, `read_story` |
| Agent tools and model-visible function | `stories-read_story` |
| Session `Tools.AvailableTools` | `mcp:stories-read_story` |
| Permission callback | server `stories`, qualified tool `stories-read_story`, read-only, no managed approval required |
| Execution events | MCP server `stories`, MCP method `read_story`, one successful completion with the same `ToolCallId` |

The host waits for a connected server with a deadline. It checks a real
tool result on the second model request and story content in the answer.
The developer has `AvailableTools = []`, no server and zero tools in the
wire request. Read-only metadata alone is not a business permission.

**Try:** in `StoryServer.Read`, temporarily change only the allowed ticket
in `ticket.ValueEquals("SHIP-50")` to `"SHIP-51"`. Leave the fixture's
request and runtime permission intact. Rerun 10.

<details>
<summary>Check scope</summary>

Invocation can be approved,
but the server must not return the story. The lesson fails rather than
treating a tool error as a successful lookup. Restore SHIP-50.
</details>

## 10.3 | Compare the wire IDs

Scripted only. Force both roles to use `build-wire`. Predict which route check intentionally fails even with plausible prose.

`Model` selects a logical ID; `Inference.Models` maps it to the named
`classroom` provider configured in `modules/Common/Lab.cs`. `WireModel`
is the name actually sent over HTTP. Look for `review-wire,review-wire`
for the tester and `build-wire` for the developer. These are distinct IDs
on the **same scripted endpoint**, not a model-quality comparison.

`session.On<ModelCallStartEvent>` and `ModelCallFinishedEvent` report two
tester dispatches and one developer dispatch, including outcome and
dispatch duration. Compare these to the wall clock around the entire
send, including tool work. `AssistantUsageEvent` reports fixture values
(30 input, 10 output when supplied), **not** measured tokens or cost.
Missing usage is not zero usage. Avoid logging raw prompts and journals.

**Try:** replace `WireModel = wire` with `WireModel = "build-wire"` only.
Both are valid local routes. Predict the tester's observed wire ID.
Rerun 10.

<details>
<summary>Check the route</summary>

The tester sends `build-wire` instead of `review-wire`. The route check stops
the lab. Restore `WireModel = wire`.
</details>

## 10.4 | Change the storage owner

Scripted only. Resume North's journal as South. Predict where the intentional failure occurs relative to starting the new client.

04 reused an application-owned temporary **directory**. [Storage.cs](Storage.cs) now
sets `SessionFsConfig` and binds a `MemoryJournal` via the per-session
`State.CreateSessionFsProvider` on create **and** resume. Paths are virtual
dictionary keys. The first runtime writes `events.jsonl` and exits. The
host denies South, authorizes North before resume, and binds the original
provider to the same ID in a replacement runtime. The lab requires a
nonempty journal, a new read and the original user and assistant events.
No additional prompt is needed for the replay.

**Try:** change only `string id = journal.For("North");` to use `"South"`.
Rerun 10.

<details>
<summary>Check authorization and restore</summary>

The second owner check stops the run before the second client
opens. Restore North and rerun. Expect `North recovered the exchange`
and four requests. A session ID by itself is not proof of ownership.
</details>

**Debrief:** this text-only provider supports a single teaching session,
not a general filesystem. Metadata is simplified; memory survives child
replacement, **not** application exit. A service needs authenticated
identity, isolation, retention, concurrency and storage failure policies.
It may need to resolve unopened sessions. Storage does not scope host tools.
Which facts would you retain as metrics without retaining customer data?

**Version note:** the lab targets `Microsoft.Copilot.SDK` 2.0.15. Named
provider options and generated RPC surfaces are experimental where marked
`MCPSDK001`. See the versioned [SDK types](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/dotnet/src/Types.cs)
and [SessionFs provider contract](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/dotnet/src/SessionFsProvider.cs).
