# 00 | Who owns the runtime? (10 min)

## 00.1 | Ping the runtime, not a model

Start at the repository root. Which part of the stack can you check without a session, provider or credential?

```powershell
.\run.ps1 00
```

```bash
bash run.sh 00
```

Direct equivalent:

```text
dotnet run --project modules/00-Preflight
```

<details>
<summary>Check the signal</summary>

Expect `In-process ping OK`. The native runtime responds, but you have not proved model access.
</details>

The first build needs internet to acquire packages and the matching native bundle.
If it fails here, troubleshoot SDK selection, platform or the bundle before sign-in.

## 00.2 | What can the route actually do?

Probe scripted inference. Look for a final answer, streaming fragments, a valid rule and a matching tool call.

```powershell
.\run.ps1 00 -Probe
```

```bash
bash run.sh 00 --probe
```

**Before class:** after the build, follow [model setup](../../LIVE.md).
`.\setup.ps1` or `source ./setup.sh` selects an approved model in the
current shell. `list` selects metadata-only discovery for Copilot or a
local server; repeat setup with an actual ID before probing.

**Only with authorization**, opt into a real model (up to three logical turns, potential cost).

```powershell
.\run.ps1 00 -Live
```

```bash
bash run.sh 00 --live
```

Both probes use the same stdio path as the labs,
not the in-process ping. Inspect [Capabilities.cs](Capabilities.cs): one streamed no-tools
request checks final response, SDK deltas and strict rule JSON. Another
session checks an authorized and correlated `read_ticket` execution.
A partial result exits nonzero; select scripted mode explicitly for
missing capabilities. A valid rule shape is not a business verdict.

## 00.3 | Move the runtime into a child process

In a key-free shell, change only the transport in `Program.cs`. Predict whether the no-flag ping still works.

**Trace the no-flag ping:** `Program.cs` chooses `Empty` (capabilities) and `ForInProcess`
(transport). `StartAsync` starts the client, `PingAsync` checks connectivity,
`await using` closes the client, and the host deletes only its temporary home.
In-process is the v2 default absent an override. It avoids a process hop, but
a native crash can end the host and there is no per-client environment map.

**Stretch:** replace `ForInProcess(baseDirectory: home.FullName)` temporarily
with `ForSpawnedStdio(baseDirectory: home.FullName, workingDirectory: home.FullName)`.
Update the print label, run again, then restore the original.

<details>
<summary>Hint and result</summary>

Keep `Empty` and `UseLoggedInUser = false` unchanged. Both ping; only the second uses a child and stdio.
</details>

**Debrief:** the [turn labs](../01-FirstTurn/README.md) deliberately use stdio
for an explicit child environment in local mode and an actual process restart
in 04. Neither transport is a sandbox. `CodingAgent` opts into a CLI-like
environment; `Empty` lets the application choose exposure. A shared attached
runtime moves availability, authentication and transport protection to its
operator. Do not expose a plaintext TCP listener to an untrusted network.
