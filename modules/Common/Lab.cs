using Microsoft.Copilot;

namespace Workshop;

public sealed class Lab
{
    private readonly string home;
    private readonly ScriptedModel? model;
    private readonly ProviderProfile? profile;
    public bool Live => profile is not null;
    public bool Listing => profile?.Model == "list";
    public bool? CatalogTools { get; private set; }
    public string Route => profile?.Label ?? $"scripted/{model!.WireModel}";
    public IReadOnlyList<WireRequest> LocalRequests => Local.Requests;
    private ScriptedModel Local => model ?? throw new InvalidOperationException("Requires local inference.");
    private Lab(string home, ScriptedModel? model, ProviderProfile? profile) =>
        (this.home, this.model, this.profile) = (home, model, profile);

    public static string Read(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name + ".txt")).Trim();

    public static string Prompt(string name, string story = "story") => $"{Read(name)}\n\n{Read(story)}";

    public static Task<int> RunAsync(string[] args, Func<Lab, CancellationToken, Task> lesson, string slot = "main")
    {
        if (args is not ([] or ["--live"] or ["--scripted"]))
        {
            Console.Error.WriteLine("Use --live with a selected profile, or --scripted for the local fixture.");
            return Task.FromResult(2);
        }
        return ExecuteAsync(args is ["--live"], slot, (lab, _, ct) => lesson(lab, ct));
    }

    public static Task<int> RunHybridAsync(bool live, Func<Lab, Lab, CancellationToken, Task> lesson) =>
        ExecuteAsync(live, null, lesson);

    private static async Task<int> ExecuteAsync(bool live, string? slot, Func<Lab, Lab, CancellationToken, Task> lesson)
    {
        bool hybrid = slot is null;
        Console.WriteLine(live ? "LIVE | selected provider | may incur usage"
            : "LOCAL | real Copilot runtime | scripted loopback model (no AI)");
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        void Cancel(object? sender, ConsoleCancelEventArgs e) { e.Cancel = true; deadline.Cancel(); }
        Console.CancelKeyPress += Cancel;
        var directory = Directory.CreateTempSubdirectory("ship-lab-");
        try
        {
            var first = live ? ProviderProfile.FromShell(slot ?? "tester") : null;
            var second = live && hybrid ? ProviderProfile.FromShell("developer") : null;
            if (hybrid && first is not null && second is not null)
            {
                if (first.Model == "list" || second.Model == "list" ||
                    (first.Provider, first.Model, first.Endpoint) == (second.Provider, second.Model, second.Endpoint))
                    throw new InvalidDataException("Select two different, explicit tester and developer routes.");
                first.Credential(Environment.GetEnvironmentVariable);
                second.Credential(Environment.GetEnvironmentVariable);
            }
            await using var model = live ? null : await ScriptedModel.StartAsync(deadline.Token, hybrid ? "review-wire" : ScriptedModel.Model);
            await using var other = !live && hybrid ? await ScriptedModel.StartAsync(deadline.Token, "build-wire") : null;
            var primary = new Lab(directory.CreateSubdirectory(slot ?? "tester").FullName, model, first);
            var developer = hybrid ? new Lab(directory.CreateSubdirectory("developer").FullName, other, second) : primary;
            Console.WriteLine(hybrid ? $"Tester route: {primary.Route}\nDeveloper route: {developer.Route}" : $"Route: {primary.Route}");
            await lesson(primary, developer, deadline.Token);
            if (model is not null)
                Console.WriteLine($"Loopback inference requests: {model.Requests.Count + (other?.Requests.Count ?? 0)}");
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("Cancelled or timed out. No release.");
            return 1;
        }
        catch (TimeoutException)
        {
            Console.Error.WriteLine("Operation timed out. Discard this session; check cancellation and runtime health. No release.");
            return 1;
        }
        catch (UnauthorizedAccessException)
        {
            Console.Error.WriteLine("Access denied. Check the session owner and storage permissions. No release.");
            return 1;
        }
        catch (System.Text.Json.JsonException)
        {
            Console.Error.WriteLine("Stopped: invalid JSON artifact. Check the exact schema; no evaluation or release.");
            return 1;
        }
        catch (InvalidDataException ex)
        {
            Console.Error.WriteLine($"Stopped: {ex.Message}");
            return 1;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException
            or RemoteRpcException or System.ComponentModel.Win32Exception or HttpRequestException)
        {
            string detail = live ? "Check sign-in or key, approved endpoint, deployment, wire API and model capabilities. No fallback."
                : ex.Message;
            Console.Error.WriteLine($"Runtime or infrastructure failure ({ex.GetType().Name}): {detail}");
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= Cancel;
            directory.Delete(recursive: true);
        }
    }

    public CopilotClient NewClient(SessionFsConfig? storage = null)
    {
        var child = new Dictionary<string, string>
        {
            ["HOME"] = home, ["USERPROFILE"] = home, ["TEMP"] = home, ["TMP"] = home,
            ["COPILOT_TELEMETRY_DISABLED"] = "true"
        };
        foreach (var name in new[] { "SystemRoot", "PATH", "PATHEXT" })
            if (Environment.GetEnvironmentVariable(name) is { } value)
                child[name] = value;

        bool copilot = profile?.Copilot == true;
        if (copilot)
        {
            // The signed-in runtime needs its normal account directories, not unrelated API keys.
            foreach (var name in new[] { "HOME", "USERPROFILE", "LOCALAPPDATA", "APPDATA", "XDG_CONFIG_HOME", "XDG_DATA_HOME",
                "GH_HOST", "GH_CONFIG_DIR", "HOMEDRIVE", "HOMEPATH", "ProgramData", "ProgramFiles", "windir",
                "COMSPEC", "NODE_EXTRA_CA_CERTS", "SSL_CERT_FILE" })
                if (Environment.GetEnvironmentVariable(name) is { } value)
                    child[name] = value;
        }
        return new CopilotClient(new CopilotClientOptions
        {
            Mode = CopilotClientMode.Empty,
            SessionFs = storage,
            Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: storage is null ? home : null, workingDirectory: home,
                environment: child),
            GitHub = new() { UseLoggedInUser = copilot }
        });
    }

    public async Task StartAsync(CopilotClient client, CancellationToken ct, bool tools = false)
    {
        profile?.Credential(Environment.GetEnvironmentVariable);
        if (Listing && profile?.Local == true)
        {
            try
            {
                await profile.ListLocalModelsAsync(ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException
                || ex is OperationCanceledException && !ct.IsCancellationRequested)
            {
                throw new InvalidDataException("Cannot read local /v1/models. Check the running service and port, or supply an explicit model ID.");
            }
            return;
        }
        await client.StartAsync(ct);
        if (profile?.Copilot != true) return;
        if (!(await client.GetAuthStatusAsync(ct)).IsAuthenticated)
            throw new InvalidDataException("No existing Copilot sign-in visible. No inference attempted.");
#pragma warning disable MCPSDK001 // Catalog entries are generated RPC types.
        var models = await client.ListModelsAsync(ct);
        if (Listing)
        {
            var ids = models.Where(m => m.Policy?.State != Microsoft.Copilot.Rpc.ModelPolicyState.Disabled)
                .Select(m => m.Id).Where(ProviderProfile.ValidModel).ToArray();
            if (ids.Length == 0)
                throw new InvalidDataException($"No eligible IDs in Copilot catalog ({models.Count} entries). Check account policy and connectivity.");
            Console.WriteLine($"Model IDs (no inference): {string.Join(", ", ids)}");
            return;
        }
        var selected = models.FirstOrDefault(m => m.Id == profile.Model);
        if (selected is null || selected.Policy?.State == Microsoft.Copilot.Rpc.ModelPolicyState.Disabled)
            throw new InvalidDataException("Unavailable or disabled Copilot model. Use catalog mode before sending.");
        CatalogTools = selected.Capabilities?.Supports?.ToolCalls;
        if (tools && CatalogTools is false)
            throw new InvalidDataException("Selected model does not support tool calls. Choose another model.");
        Console.WriteLine($"Catalog: {selected.Id}; tool support: {CatalogTools?.ToString() ?? "not advertised"}");
#pragma warning restore MCPSDK001
    }

    public T Configure<T>(T options) where T : SessionOptionsBase
    {
        ArgumentNullException.ThrowIfNull(options.Tools.AvailableTools);
        options.EnableConfigDiscovery = false;
        options.WorkingDirectory ??= home;
        options.GitHub.TelemetryEnabled = false;
        options.State.EnableCrossSessionStore = false;
        options.Execution.MaxToolTurns ??= 1;
        if (profile is not null)
        {
            profile.Configure(options, Environment.GetEnvironmentVariable);
            return options;
        }

        options.GitHub.Capi = new() { Enabled = false };
        options.GitHub.FetchManagedSettings = false;
        options.Model ??= Local.WireModel;
        options.Inference.DefaultProvider = "classroom";
#pragma warning disable MCPSDK001 // Experimental named providers in SDK 2.0.15.
        options.Inference.Providers = [new()
        {
            Name = "classroom", Type = "openai", WireApi = "completions",
            BaseUrl = Local.Endpoint, ApiKey = "local-placeholder"
        }];
        options.Inference.Models ??= [new() { Id = Local.WireModel, Provider = "classroom" }];
#pragma warning restore MCPSDK001
        return options;
    }

    public Task WaitForStalledRequestAsync(CancellationToken ct) => Local.Stalled.WaitAsync(ct);

    public static async Task AbortAsync(CopilotSession session)
    {
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            await session.AbortAsync(cleanup.Token).WaitAsync(cleanup.Token);
        }
        catch (OperationCanceledException) when (cleanup.IsCancellationRequested)
        {
            throw new InvalidDataException("Abort was not acknowledged within three seconds. Discard this session.");
        }
        Console.WriteLine("AbortAsync acknowledged.");
    }

    public static async Task<string> AskAsync(CopilotSession session, string prompt, CancellationToken ct)
    {
        int calls = 0;
        using var turn = CancellationTokenSource.CreateLinkedTokenSource(ct);
        using var starts = session.On<ModelCallStartEvent>(_ => Interlocked.Increment(ref calls));
        using var failures = session.On<ModelCallFailureEvent>(_ => turn.Cancel());
        try
        {
            var answer = await session.SendAndWaitAsync(new MessageOptions { Prompt = prompt },
                TimeSpan.FromSeconds(40), turn.Token);
            return answer?.Data.Content is { Length: > 0 and <= 4096 } text && !string.IsNullOrWhiteSpace(text)
                ? text.Trim() : throw new InvalidDataException("Missing or oversized assistant answer.");
        }
        catch (Exception error) when (error is TimeoutException or OperationCanceledException)
        {
            await AbortAsync(session);
            if (!ct.IsCancellationRequested && turn.IsCancellationRequested)
                throw new InvalidDataException("Model call failed. Check credentials, model/deployment, base URL, wire format and limits. No fallback.");
            throw;
        }
        finally
        {
            Console.WriteLine($"Model starts this send: {calls}");
        }
    }
}
