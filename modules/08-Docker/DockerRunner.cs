using System.Diagnostics;
using System.Text;
using Workshop.Factory;

namespace Workshop.DockerLab;

internal static class DockerRunner
{
    private const string Image = "mcr.microsoft.com/dotnet/sdk@sha256:1c547a334138af68cb39bc40ac7cb312d805818994691ac7bd4548340947a0fa";
    private const string Project = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>net10.0</TargetFramework>
            <EnableDefaultItems>false</EnableDefaultItems>
            <UseAppHost>false</UseAppHost>
            <UseSharedCompilation>false</UseSharedCompilation>
          </PropertyGroup>
          <ItemGroup><Compile Include="Program.cs" /></ItemGroup>
        </Project>
        """;

    private const string Script = """
        set -eu
        read -r project
        read -r source
        printf '%s' "$project" | base64 -d > Probe.csproj
        printf '%s' "$source" | base64 -d > Program.cs
        printf '%s' '<configuration><packageSources><clear /></packageSources></configuration>' > NuGet.Config
        dotnet build Probe.csproj --disable-build-servers --nologo -v:q >&2
        exec dotnet bin/Debug/net10.0/Probe.dll
        """;

    private static string Harness(Candidate change, TestPlan tests)
    {
        var probes = Instructor.Checks.Select(c => $"Check({c.Cents}, {c.Expected}, \"I\");");
        return $$"""
            using System;
            static class Probe
            {
                {{change.Source}}
                {{tests.Source}}
                static void Check(int cents, int expected, string owner = "T")
                {
                    int actual = Free(cents) ? 0 : 495;
                    string verdict = actual == expected ? "PASS" : "FAIL";
                    Console.WriteLine($"{owner}:{cents}:{expected}:{actual}:{verdict}");
                }
                static void Main()
                {
                    Tests();
                    {{string.Join("\n", probes)}}
                    Console.WriteLine("END");
                }
            }
            """;
    }

    public static async Task<string> RunAsync(Candidate change, TestPlan tests, CancellationToken ct)
    {
        var start = new ProcessStartInfo("docker")
        {
            UseShellExecute = false, RedirectStandardInput = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            ArgumentList =
            {
                "run", "--rm", "-i", "--pull=never", "--network=none", "--read-only",
                "--cap-drop=ALL", "--security-opt=no-new-privileges", "--user=1654:1654",
                "--cpus=1", "--memory=768m", "--memory-swap=768m", "--pids-limit=96",
                "--log-driver=none", "--ulimit=nofile=512:512",
                "--tmpfs=/work:rw,noexec,nosuid,nodev,size=128m,mode=1777",
                "--tmpfs=/tmp:rw,noexec,nosuid,nodev,size=64m,mode=1777", "--workdir=/work",
                "--env=HOME=/work", "--env=DOTNET_CLI_HOME=/work", "--env=DOTNET_CLI_TELEMETRY_OPTOUT=1",
                "--env=DOTNET_GENERATE_ASPNET_CERTIFICATE=false", "--env=DOTNET_NOLOGO=1",
                "--entrypoint=/usr/bin/timeout", Image, "-k", "2s", "45s", "/bin/sh", "-ec", Script.ReplaceLineEndings("\n")
            }
        };
        start.Environment.Clear();
        foreach (string name in new[] { "PATH", "PATHEXT", "SystemRoot", "HOME", "USERPROFILE", "APPDATA",
            "LOCALAPPDATA", "TEMP", "TMP", "XDG_RUNTIME_DIR", "DOCKER_CONFIG", "DOCKER_CONTEXT", "DOCKER_HOST" })
            if (Environment.GetEnvironmentVariable(name) is { } value)
                start.Environment[name] = value;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start Docker.");
        var token = limit.Token;
        try
        {
            Task<string> stdout = ReadBoundedAsync(process.StandardOutput, token);
            Task<string> stderr = ReadBoundedAsync(process.StandardError, token);
            static string Encode(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
            string payload = $"{Encode(Project)}\n{Encode(Harness(change, tests))}\n";
            await process.StandardInput.WriteAsync(payload.AsMemory(), token);
            process.StandardInput.Close();
            await Task.WhenAll(process.WaitForExitAsync(token), stdout, stderr);
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"Docker/build failed ({process.ExitCode}). Check engine and pinned image. {await stderr}");
            return await stdout;
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, CancellationToken ct)
    {
        var buffer = new char[8193];
        int count = await reader.ReadBlockAsync(buffer.AsMemory(), ct);
        if (count == buffer.Length) throw new InvalidDataException("Container output exceeded 8192 characters.");
        return new string(buffer, 0, count);
    }
}
