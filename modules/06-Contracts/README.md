# 06 | A valid contract can still be wrong (25 min)

**Goal:** turn an untrusted answer into a bounded change to a real .NET checkout.
Separate parsing, permitted operations and evidence of business correctness.

First write down the required charges for 4999, 5000 and 5001 cents.
Shipping costs 495 cents and becomes free starting at EUR 50 after discounts.
After [setup](../../LIVE.md) run `.\run.ps1 06 -Live` or `bash run.sh 06 --live`
(one logical turn). Inspect the validated operator, threshold and **actual**
charges. A correct first answer is valid. A malformed answer must stop,
not be repaired by weakening validation.

**Scripted path and edit:** then run from the repository root:

```text
dotnet run --project src/Checkout -- 5000
dotnet run --project modules/06-Contracts
dotnet test tests --filter ShippingPromise
```

Alternatively use `.\run.ps1 06` or `bash run.sh 06` for the middle command.
The unmodified checkout charges 495 cents. The local assistant supplies `>` and
5000. Its proposal passes strict JSON and range checks, still charges 495 at
5000, but charges 0 at 5001. The three independent tests use a *different*,
human-proposed rule. Their green result does not certify the model's answer.

Read `Program.cs`, `../Factory/Contracts.cs`, `../Factory/RuleTrack.cs` and
`../../src/Checkout/Shipping.cs`. `SendAndWaitAsync` returns text. The host rejects
unknown and duplicate fields, missing values and unsupported operators; it never
evaluates a string as an expression. A typed SDK response would still require
domain checks. The policy is installed only for one in-memory quote, not deployed.

## Exercise: product changes the minimum to EUR 60

Do this **without editing the scripted model**, calling live AI or replacing
the instructor gate. In `tests/RequirementTests.cs`, replace just the three
input amounts with 5999, 6000 and 6001. Keep the expected charges and the
candidate unchanged. Predict the failure, then run:

```text
dotnet test tests --filter ShippingPromise
```

<details>
<summary>Hint and solution after your prediction</summary>

Look for a newly paid cart that used to be free. If every case passes,
check whether you changed both the requirement and implementation at once.

**Solution:** 5999 should cost 495 but actually costs 0. Change only
`new ShippingRule(5000, ">=")` to `new ShippingRule(6000, ">=")` and repeat.
All three should pass. Change `>=` to `>` and see 6000 fail instead. Restore the
three amounts and original rule before continuing. This is an isolated contract
experiment, not a change to the workshop story or its release checks.
</details>

Restore the original three amounts and rule, and confirm three passing tests.

**Debrief:** who owns the new requirement? For a real migration, revise the
story, the instructor's independent expectations and the coverage requirements
before asking either agent for work. Check a previously free cart as well as the
new boundary. Treat stale fixtures as stale inputs, not proof of model behavior.
Next, run [07](../07-Factory/README.md) to evaluate the actual candidate.
