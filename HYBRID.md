# Hybrid 07 | Two model routes, one release decision (20 min)

## 07H.1 | Rehearse two routes without accounts

Run the scripted hybrid factory. Distinguish the tester endpoint from the developer endpoint. Expect a deliberate RED, then HOLD with Enter.

```powershell
.\run.ps1 07 -HybridScripted
```

```bash
bash run.sh 07 --hybrid-scripted
```

Keep Paper Kite's shipping story and host checks unchanged.
Choose different AI providers or model IDs for test design and development.
This is an optional extension to the .NET 10 / Microsoft.Copilot.SDK
2.0.15 workshop. Only 07 supports hybrid routing. No Docker is needed.

Build with `dotnet build Workshop.slnx` in a key-free terminal at the
workshop root. A cart costs 495 cents to ship until free shipping starts
at EUR 50 after discounts. Record the charges at 4999, 5000 and 5001 cents.
Predict which information each role should see before you run.

<details>
<summary>Check the routes</summary>

Look for `scripted/review-wire`
and `scripted/build-wire`. These are **different loopback endpoints** with
deterministic responses, not two live models.

The SDK really creates the
sessions. The tester produces a plan once. The first proposal fails at
the boundary, the next passes on unchanged cases and the human gate opens.
Press Enter for HOLD. Expect three total loopback calls. To examine
endpoint-specific inputs run `dotnet test tests --filter SeparateEndpoints`
and read [ProviderTests.cs](tests/ProviderTests.cs).
</details>

## 07H.2 | Select real routes deliberately

Opt in only if both routes are authorized. Configure two roles in one shell using non-secret preferences. Probes can cost up to three turns each.

In a fresh shell use [provider setup](LIVE.md) with `tester` and
`developer` instead of `main`. Interactive PowerShell: `.\setup.ps1 tester`
then `.\setup.ps1 developer`. Bash: `source ./setup.sh tester` then
`source ./setup.sh developer`. The main profile is not reused as a fallback.
Use different models, providers or approved endpoints. Do not use `list`
for the factory. For example, **only if already authorized and available**:

```powershell
.\setup.ps1 tester copilot ENABLED_ID
.\setup.ps1 developer ollama SERVED_TAG
```

```bash
source ./setup.sh tester copilot ENABLED_ID
source ./setup.sh developer ollama SERVED_TAG
```

Replace placeholders. Two different enabled Copilot IDs also work as a
mixed-model exercise. For a keyed profile substitute the matching role
in the environment name, e.g. `WORKSHOP_TESTER_ANTHROPIC_KEY` or
`WORKSHOP_DEVELOPER_AZURE_KEY` plus `WORKSHOP_DEVELOPER_AZURE_TRUST`.
Supply only dedicated credentials to approved services. No key in setup,
files, commands or model input. The host checks both credential bindings
before the first turn. Remote access or a deployment can still fail later.
Never share a key between endpoints. Close the dedicated shell afterward.

**Cost checkpoint:** role probes are optional, up to three logical turns
**each**. Run one at a time:

```powershell
.\run.ps1 00 -CheckTester
```

```bash
bash run.sh 00 --check-tester
```

```powershell
.\run.ps1 00 -CheckDeveloper
```

```bash
bash run.sh 00 --check-developer
```

Inspect each result separately. The factory needs validated structured
output, not tool use or streaming. A successful rule probe does not prove
the tester can produce an acceptable plan. Missing or malformed artifacts
stop the run. The probe's read-only tool is not attached to factory roles.

## 07H.3 | Compare real routes

**Live, may cost:** authorize story and failure sharing across both routes. Budget one tester and up to two developer turns. Enter holds.

```powershell
.\run.ps1 07 -Hybrid
```

```bash
bash run.sh 07 --hybrid
```

Check the two choices and permission to send the synthetic story to both.
The second provider can also receive failed observations derived from the
first provider's tests. This is a real data-sharing decision. Budget **one**
tester turn and **up to two** developer turns, in addition to any probes.
Run once.

| Inspect | Require |
|---|---|
| Tester route | The selected profile, one reviewed handoff of 3-8 distinct charges including the boundary trio, no developer code. |
| Developer route | Separate runtime, separate history and no tools. Initial input is the story and rule contract, not the plan. |
| Host | Same frozen plan plus five instructor rows. The host executes `Shipping.Quote` and compares actual charges. |
| Feedback | Only evaluated RED permits a repair. Failed rows go to the same developer; the tester cannot rewrite expectations. |
| Gate | All checks GREEN, then deliberate human review. Enter holds; redirected input cannot approve. No deployment occurs. |

**Exercise:** compare your two reports. Count plan cases, passing and
failing observations and model starts by role. Do not award points for a
particular model's wording. A correct first proposal may skip repair.
If either service fails, stop: do not send the work to an alternate
service automatically. Reproduce the repair explicitly with scripted mode.

**Code trace:** `modules/07-Factory/Program.cs` calls `Lab.RunHybridAsync`
and `SoftwareFactory.RunHybridAsync`. The first trusted client closes
before the second starts. Separate temporary homes and filtered child
environments keep role credentials apart; the ordinary factory's validation,
repair budget and human gate are reused. Model routing is the SDK's native
[BYOK mapping](https://github.com/microsoft/copilot-sdk/blob/v2.0.15/docs/auth/byok.md),
not a wrapper around another agent framework or CLI. Named providers are
experimental in 2.0.15. Routes are configuration evidence, not attestations
of a vendor's internal backend.

**Debrief:** would different models eliminate correlated mistakes? Identify
the independent check that protects the exact boundary, and one reason to
hold a fully green result. Neither model is the release authority.
