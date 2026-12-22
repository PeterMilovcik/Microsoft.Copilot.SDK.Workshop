# Choose a model once | Microsoft Copilot SDK 2.0.15

**Before class:** use a trusted workshop copy with only the synthetic Paper
Kite inputs. Review `data/`, `prompts/` and the endpoint's data policy.
Use .NET 10 and PowerShell 7 or Bash at the repository root. Build **before**
loading any keys. Neither command sends a model prompt.

```text
dotnet build Workshop.slnx
dotnet run --no-build --project modules/00-Preflight
```

## 1. Choose your main model

In a fresh terminal run **`.\setup.ps1`** or **`source ./setup.sh`**.
Enter a provider name from the table, a model ID or Azure deployment and
any requested base URL and wire format. Only enter non-secret settings.
Setup validates syntax, not credentials, connectivity or capability.

The selection lives in `WORKSHOP_MAIN` in **this shell only**. Do not
launch setup via `pwsh -File` or `bash setup.sh`: a child cannot configure
its parent. There is no settings file to commit or trust. To change a
selection repeat setup; to discard it close the shell. Legacy
`WORKSHOP_MODEL` alone still selects a Copilot ID for `-Live` until you
run main setup. Without a selection live runs stop.

**Noninteractive equivalent:** append one row below to `.\setup.ps1 main`
or `source ./setup.sh main`. Replace capitalized placeholders. Choose one
row, not the entire table.

| Arguments after `main` | Access and interpretation |
|---|---|
| `copilot MODEL` | Existing authorized GitHub Copilot sign-in and an enabled catalog ID. If a Claude model is listed, this is Copilot access, not a separate Anthropic key. |
| `azure DEPLOYMENT https://RESOURCE.openai.azure.com/openai/v1 responses` | Microsoft Foundry/Azure OpenAI v1. A matching `https://RESOURCE.services.ai.azure.com/openai/v1` base is also accepted. Use the actual deployment name, not a portal URL or assumed base model. |
| `openai MODEL responses` | OpenAI API at `https://api.openai.com/v1`, separate API billing. |
| `anthropic MODEL` | Direct Anthropic Messages API at `https://api.anthropic.com`. Requires Anthropic API access. A Claude Code login/subscription is **not** an API key; there is no CLI wrapper or credential import. |
| `gemini MODEL` | **Experimental** native Google Gemini Interactions API at `https://generativelanguage.googleapis.com/v1beta`. Not Vertex AI or a Chat Completions shim. |
| `ollama MODEL` | Already running Ollama at `http://127.0.0.1:11434/v1`. Use an available tag, e.g. `name:tag`. |
| `lmstudio MODEL` | Already running LM Studio at `http://127.0.0.1:1234/v1`. Use the served model identifier. |
| `foundry-local MODEL http://127.0.0.1:PORT/v1` | Foundry Local uses a dynamic port. Check the existing service's status; do not guess a port. |
| `gateway MODEL https://GATEWAY.example/v1` | Separately approved OpenAI-compatible gateway, e.g. a managed vLLM or LiteLLM service. Dedicated gateway key only. |

OpenAI-style routes default to `completions` (Chat Completions); append
`responses` instead if required. Match the deployment's supported API.
Do not append `/chat/completions`, `/responses`, an API version query or
credentials. The Azure preset uses **v1** with an API key and SDK type
`openai`. Native versioned Azure routes and Entra token acquisition are
not implemented here. Anthropic and Gemini select their native protocols.
Ollama and LM Studio accept an optional custom loopback `/v1` base before
the wire format. The three local profiles send **no key** and require
`localhost` or `127.0.0.1`. No service starts or models download in setup.
Real local inference may still use significant resources; verify that your
server is not forwarding elsewhere or automatically loading a different model.

### Discovery without a model turn

Use `list` as the model for Copilot or any of the three local profiles.
For example, in PowerShell:

```powershell
.\setup.ps1 main copilot list
.\run.ps1 00 -Live
.\setup.ps1 main copilot MODEL
```

Or in Bash, for an already running local service:

```bash
source ./setup.sh main ollama list
bash run.sh 00 --live
source ./setup.sh main ollama MODEL
```

`list` with 00 (also 01) makes a metadata request, not an inference call.
Copilot checks existing authentication and lists non-disabled client
catalog IDs. Local discovery reads `/v1/models` without credentials or
redirects. If unsupported, enter an explicit local ID. For the other cloud
APIs and gateways use the provider's own deployment/model inventory and
an explicit ID. Never treat discovery as proof of tool support.

## 2. Authorize only the selected endpoint

**Skip this section for Copilot and local profiles.** For cloud APIs,
inject the exact variable below through an approved secret manager into
a dedicated session. No keys in source, setup arguments, URLs, terminal
history, logs, model prompts, `.env` or profile strings. Do not dump the
environment. Never reuse Copilot or another vendor's credential.

| Provider | Required key variable | Independent trust setting |
|---|---|---|
| `openai` | `WORKSHOP_MAIN_OPENAI_KEY` | Fixed vendor URL |
| `anthropic` | `WORKSHOP_MAIN_ANTHROPIC_KEY` | Fixed vendor URL |
| `gemini` | `WORKSHOP_MAIN_GEMINI_KEY` | Fixed vendor URL |
| `azure` | `WORKSHOP_MAIN_AZURE_KEY` | `WORKSHOP_MAIN_AZURE_TRUST` |
| `gateway` | `WORKSHOP_MAIN_GATEWAY_KEY` | `WORKSHOP_MAIN_GATEWAY_TRUST` |

For Azure or gateway independently confirm the exact non-redirecting HTTPS
base with your administrator. Set the trust variable to that approved URL,
including the path, **without** a trailing slash. Never derive it from an
untrusted profile. This is an application guard against mismatched endpoints,
not certificate pinning or a substitute for egress controls. Rotate the
corresponding key when changing resources. Only use reviewed endpoints.

Example for Azure if your organization permits masked console entry.
Disable shell tracing and recording first. Enter the key at the **hidden**
read only; the commands themselves contain no secret. Substitute the
approved resource name, not a model name.

```powershell
$env:WORKSHOP_MAIN_AZURE_TRUST = 'https://RESOURCE.openai.azure.com/openai/v1'
$env:WORKSHOP_MAIN_AZURE_KEY = Read-Host 'Azure API key' -MaskInput
```

```bash
export WORKSHOP_MAIN_AZURE_TRUST='https://RESOURCE.openai.azure.com/openai/v1'
IFS= read -rs -p 'Azure API key: ' WORKSHOP_MAIN_AZURE_KEY; echo
export WORKSHOP_MAIN_AZURE_KEY
```

Environment variables are not vaults. Use a trusted machine, no unrelated
commands or builds in this shell, and close it after the lab. Live launchers
run the prebuilt Debug DLL, not a restore or build. Use a separate key-free
shell for edits, scripted practice and tests. Rebuild after restoring edits.
The host supplies only the matching key via SDK configuration to the chosen
runtime. A restricted child environment excludes the other profiles' keys;
only the Copilot path enables existing user authentication. A model requiring
different authentication needs a separately reviewed integration.

## 3. Prove the route, then choose labs

**Explicit spend decision:** with a real model ID selected, the next command
can consume up to three logical turns and incur charges. Run just one:
`.\run.ps1 00 -Live` or `bash run.sh 00 --live`. Without authorization,
use `.\run.ps1 00 -Probe` or `bash run.sh 00 --probe` for a clearly
scripted rehearsal. With no flags, 00 only pings the in-process runtime.

1. One no-tools send requests a rule with streaming enabled. Look for
   a nonempty final answer, nonempty SDK deltas and a strict JSON rule
   accepted by the real parser. A valid shape does not prove a correct rule.
2. A separate session permits only `read_ticket`. Expect one permission
   decision, one invocation, one authorized read and correlated successful
   execution events. A textual claim is insufficient. The follow-up answer
   is part of the two-turn tool allowance.
3. A partial check exits nonzero. Use only observed capabilities: response
   for 01, deltas for 02, completed lookup for 03-05 and structured output
   as a starting point for 06-08. None guarantees later behavior, a valid
   test plan or C# generation. Do not infer capabilities from vendor names.

For an authorized run use `.\run.ps1 01 -Live` or `bash run.sh 01 --live`
and change the number for each subsequent lab. Stop between labs. The
table counts maximum logical model turns per **unchanged** run. No
application retry loop. Logical starts do not measure HTTP retries, tokens
or billing. No access, bad endpoint, failed probe or quota limit? Stop;
choose `-Scripted` or `--scripted` deliberately in a key-free shell. No
provider switch or fallback is automatic.

| Lab | Max | Evidence from an actual model |
|---|---:|---|
| 01 | 1 | Nonempty summary; independently check the amount and units. |
| 02 | 1 | Nonempty deltas then final answer, visible once. Missing deltas are not proof of streaming. |
| 03 | 2 | Matched `read_ticket`, decisions/calls/authorized reads `1/1/1`. |
| 04 | 3 | Rights checked before cold resume, prior exchange present, fresh authorized lookup. |
| 05 | 4 | Two concurrent sessions, each with its own store. Skip live if concurrency is unsuitable. |
| 06 | 1 | Strictly validated rule, actual quotes for 4999/5000/5001; judge against the story. |
| 07 | 3 | Reviewed tester cases, separate developer, actual evidence, at most one repair, then human HOLD. |
| 08 optional | 3 | Different strict C# method contracts; only use the approved restricted Docker runner. |

01-07 once plus the probe is at most **18 logical turns**, not a spending
guarantee. A shorter demonstration is 00 probe plus 07 (at most six).
09, 10, the recovery/denial flags and deterministic fault-injection exercises
are scripted only. A real local model uses **live** mode, not scripted mode.

**Interpret 07:** the tester gets requirements, not candidate code. Check
the 3-8 distinct cases including the exact boundary. The host freezes them
and uses five independent checks. One-shot GREEN needs no repair. Evaluated
RED sends failed observations to the same developer, once. A second RED,
invalid artifact, missing evidence or infrastructure error stops the run.
No deployment. Press Enter for HOLD. To reproduce the repair rather than
trying to force a model mistake, rerun 07 scripted. To compare two real
profiles see [the hybrid assignment](HYBRID.md).

**Troubleshooting:** verify the existing Copilot sign-in and selected host
or the provider-specific key, deployment, base, trust and wire API. A local
catalog failure may simply mean that the server does not implement listing.
Do not submit credentials to diagnose a failure. On timeout discard the
session, check outstanding effects and use scripted 02 `--recover`. A
failed call is not a refund. Never weaken checks to obtain a green demo.

**Under the hood:** see `modules/Common/ProviderProfile.cs` and `Lab.cs`.
The SDK handles authentication for Copilot. For BYOK the host disables
CAPI, registers one named `Inference.Providers` connection, points
`Inference.Models` to it and selects the logical ID `selected`. `ModelId`
informs behavior; `WireModel` sends the chosen deployment or model ID.
The host reapplies these on resume. The named-provider surface and some
RPC metadata are **experimental** in this stable SDK package.

Sources: [2.0.15 BYOK guide](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/docs/auth/byok.md),
[pinned .NET contracts](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/dotnet/src/Types.cs),
[Azure v1](https://learn.microsoft.com/azure/ai-foundry/openai/api-version-lifecycle),
[OpenAI models](https://platform.openai.com/docs/models),
[Anthropic API](https://platform.claude.com/docs/en/api/overview),
[Gemini Interactions](https://ai.google.dev/gemini-api/docs/interactions),
[Ollama](https://docs.ollama.com/api/openai-compatibility),
[LM Studio](https://lmstudio.ai/docs/developer/openai-compat),
[Foundry Local](https://foundrylocal.ai/).
