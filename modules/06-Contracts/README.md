# 06 | A valid contract can still be wrong (25 min)

## 06.1 | Predict the shipping charges

Shipping costs 495 cents and becomes free starting at EUR 50 after discounts. Write the charges for 4999, 5000 and 5001 cents.

Separate parsing, permitted operations and evidence of business correctness.
Which input distinguishes a strict comparison from an inclusive one?

**Optional live run:** after [setup](../../LIVE.md), allow one logical turn (may cost).

```powershell
.\run.ps1 06 -Live
```

```bash
bash run.sh 06 --live
```

Inspect the validated operator, threshold and **actual**
charges. A correct first answer is valid. A malformed answer must stop,
not be repaired by weakening validation.

## 06.2 | Does a valid rule keep the promise?

Run the baseline, scripted proposal and independent tests. Which rule do the green tests actually cover?

```text
dotnet run --project src/Checkout -- 5000
dotnet run --project modules/06-Contracts
dotnet test tests --filter ShippingPromise
```

Alternatively use `.\run.ps1 06` or `bash run.sh 06` for the middle command.

<details>
<summary>Compare the candidate and the test subject</summary>

The scripted `>` passes validation but still charges 495 at 5000. The green tests check a different, human-proposed rule.

The unmodified checkout charges 495 cents. The proposal charges 0 at
5001, one cent too late. The three independent tests do not certify the model's answer.
</details>

Read `Program.cs`, [Contracts.cs](../Factory/Contracts.cs), [RuleTrack.cs](../Factory/RuleTrack.cs) and
[Shipping.cs](../../src/Checkout/Shipping.cs). `SendAndWaitAsync` returns text. The host rejects
unknown and duplicate fields, missing values and unsupported operators; it never
evaluates a string as an expression. A typed SDK response would still require
domain checks. The policy is installed only for one in-memory quote, not deployed.

## 06.3 | Move the inclusive minimum to EUR 60

In `RequirementTests.cs`, change only the inputs to 5999, 6000 and 6001. Predict the intentional failure. No live calls.

```text
dotnet test tests --filter ShippingPromise
```

In [RequirementTests.cs](../../tests/RequirementTests.cs) keep the expected
charges and the candidate unchanged. Do not edit the scripted model or the instructor gate.

<details>
<summary>Hint: which cart changed?</summary>

Look for a newly paid cart that used to be free. If every case passes,
check whether you changed both the requirement and implementation at once.
</details>

<details>
<summary>Solution and recovery</summary>

**Solution:** 5999 should cost 495 but actually costs 0. Change only
the threshold in the rule to 6000 and repeat.

Replace `new ShippingRule(5000, ">=")` with `new ShippingRule(6000, ">=")`.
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
