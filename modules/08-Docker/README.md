# 08 | Real C# implementation and tests, Docker only (45 min)

## 08.1 | Check the Docker boundary

**Optional.** Use only an approved, disposable Linux-container environment. Skip without Docker. Never build generated code on the host.

Keep the same story, independent tester, feedback budget and human
gate while moving compilation and execution outside the host. The agent
sessions still have **no tools**. Skip this lab without a trusted local
Docker engine running Linux containers. Do not substitute a host build.

The instructor should approve the Docker context and image. Use a patched,
disposable lab machine; never point this at a shared production daemon.
Pull the pinned .NET 10 SDK image once while online. These commands work in
PowerShell or Bash from the repository root:

```text
docker info --format '{{.OSType}}'
docker pull mcr.microsoft.com/dotnet/sdk@sha256:1c547a334138af68cb39bc40ac7cb312d805818994691ac7bd4548340947a0fa
```

The first line should print `linux`. Stop if the engine or image is missing.
`--pull=never` prevents a surprise image download at execution. Keep the
image digest and [DockerRunner.cs](DockerRunner.cs) in sync when deliberately updating.

## 08.2 | Run the C# factory

Approved Docker required even when scripted. Expect a deliberate RED and one repair in two containers. **Enter holds.**

```powershell
.\run.ps1 08 -Scripted
```

```bash
bash run.sh 08 --scripted
```

Equivalent: `dotnet run --project modules/08-Docker`. Use a key-free terminal
for this and all edits. The host builds **only trusted workshop code**.

**Optional live run:** after [setup](../../LIVE.md) and only
with approval for both inference and the Docker runner (up to three logical turns, may cost).

```powershell
.\run.ps1 08 -Live
```

```bash
bash run.sh 08 --live
```

A successful live
run requires reviewed C# methods plus complete container evidence. A
one-shot green result needs only one container. Invalid source must stop
before compilation. Press Enter to hold.

## 08.3 | Inspect the two methods

Trace the approved source through stdin to a disposable container. Why is a printed PASS not enough?

`CodeTrack` replaces `RuleTrack` in `SoftwareFactory.RunAsync`. The
developer and tester independently return one `{"source":"..."}` object
each. `prompts/code.txt` and `prompts/tests.txt` describe two deliberately
small C# grammars. For example, the local tester emits:

```csharp
static void Tests() { Check(4999, 495); Check(5000, 0); Check(5001, 0); }
```

The developer first emits `static bool Free(int cents) => cents > 5000;`.
These are real method bodies. The trusted harness supplies `Check`, calls
`Tests`, runs independent instructor probes, and compares actual charges.
The second attempt changes `>` to `>=`. Look for the actual methods, a
red tester and instructor row at 5000, then green on the same checks. Hold.
There should be three loopback requests and two disposable containers.

Read [CodeTrack.cs](CodeTrack.cs) and [DockerRunner.cs](DockerRunner.cs) together:

1. Validate ASCII, length, full method shape, literals, coverage, identity
   of reviewed source and expected charges. No arbitrary statements,
   imports, file names, packages, projects, shell arguments or entry points.
2. Pass the fixed project and assembled source **only through stdin**.
   Base64 frames the data; it is not a safety mechanism. No generated
   `.cs` or project is written on the host. The host project lists its
   three trusted compile inputs explicitly. The container creates the
   two input files in tmpfs, clears package sources, builds a fixed project
   with exactly one compile item and runs the resulting DLL.
3. Each attempt uses nonroot UID/GID 1654, a read-only root, no checkout,
   socket, credential or other host mounts, no network, no capabilities,
   no privilege escalation and no Docker log storage. Only bounded `/tmp`
   and `/work` tmpfs are requested. One CPU, 768 MiB memory with no extra
   swap, 96 PIDs, file-descriptor limit 512. Inner timeout 45 seconds with
   a 2-second kill grace, outer 60 seconds; stdout and stderr are limited
   independently to 8192 characters. `--rm` removes the stopped container.
4. Require exit zero **and** the exact ordered, complete report through
   `END`. Compare every returned observation with the trusted interpretation
   of the reviewed rule and the host-owned checks. A printed `PASS`, empty
   output, an extra row or a build failure cannot open the human gate.
   A valid report with a semantic failure, unlike broken infrastructure,
   is eligible for one repair.

## 08.4 | Reject incomplete evidence

Test the parser without Docker. Where must a duplicate case and a missing report row be rejected?

```text
dotnet test tests --filter DockerContractTests
```

Only with the approved Docker environment, check the real compilation path:

```text
pwsh -File ./verify.ps1 -Docker
```

Open [DockerContractTests.cs](../../tests/DockerContractTests.cs). The empty
`Tests()` case is already present. Predict where these two new inputs stop:

1. Add this attribute above `RejectsUnreviewableTestsBeforeDocker` alongside
   its other `[InlineData]` rows:

   ```csharp
   [InlineData("static void Tests() { Check(4999,495); Check(5000,0); Check(5001,0); Check(5000,0); }")]
   ```

2. In `RequiresCompleteOrderedEvidenceConsistentWithReviewedSource`, add
   `Report.Replace("I:5000:0:0:PASS\n", ""),` inside the `new[]` of invalid
   reports. Leave the original `Report` intact for the positive assertion.

Rerun `dotnet test tests --filter DockerContractTests`.

<details>
<summary>Check the guards and counts</summary>

A duplicate fails `Contracts.Validate`, an empty body fails the method grammar, and a missing row fails `Decode`.

Expect 12 passing tests instead of 11: one new theory row and an extra check inside an existing
test. No "fix" consists
of accepting an empty suite or disabling a container restriction.
</details>

Remove the two edits and rerun to confirm the original 11 pass.

**Debrief:** what would have to change before running arbitrary inputs?

The host has powerful access to its Docker daemon; the model does not.
Containers share a kernel and are **not** a guarantee against hostile input.
This is a tightly constrained classroom runner, not a service for arbitrary
code. The digest pins a reviewed dependency, not its future security.
Use independent infrastructure policy, stronger VM isolation, monitored
cleanup and separate credentials before considering broader execution.
Never relax the grammar to "any C#" and assume Docker alone is sufficient.
