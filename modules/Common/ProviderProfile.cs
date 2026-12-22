using System.Text.RegularExpressions;
using System.Text.Json;
using Microsoft.Copilot;

namespace Workshop;

// Only non-secret preferences belong in the profile. Never accept a credential, command
// or the name of an arbitrary environment variable from configuration.
public sealed class ProviderProfile
{
    public const string Providers = "copilot, azure, openai, anthropic, gemini (experimental), ollama, lmstudio, foundry-local, gateway";
    public string Slot { get; }
    public string Provider { get; }
    public string Model { get; }
    public string? Endpoint { get; }
    public string? Wire { get; }
    public bool Copilot => Provider == "copilot";
    public bool Local => Provider is "ollama" or "lmstudio" or "foundry-local";
    public string Label => $"{Slot}: {Provider}/{Model}" + (Wire is null ? "" : $" ({Wire})")
        + (Endpoint is null ? "" : $" at {new Uri(Endpoint).Authority}");
    private string Prefix => $"WORKSHOP_{Slot.ToUpperInvariant()}_{Provider.ToUpperInvariant()}";

    private ProviderProfile(string slot, string provider, string model, string? endpoint, string? wire) =>
        (Slot, Provider, Model, Endpoint, Wire) = (slot, provider, model, endpoint, wire);

    public static bool ValidModel(string id) =>
        Regex.IsMatch(id, @"\A[A-Za-z0-9][A-Za-z0-9_.:/+-]{0,159}\z") && !id.Contains("//")
        && !id.StartsWith("sk-", StringComparison.OrdinalIgnoreCase) && !id.StartsWith("ghp_", StringComparison.Ordinal);

    public static ProviderProfile Parse(string slot, params string[] fields)
    {
        if (slot is not ("main" or "tester" or "developer") || fields.Length is < 2 or > 4)
            throw new InvalidDataException("Use main, tester or developer, then provider model [endpoint] [wire].");
        string provider = fields[0], model = fields[1];
        if (!ValidModel(model)) throw new InvalidDataException("Enter a public model ID or deployment name, not a URL or key.");
        var settings = fields.Skip(2).ToList();
        bool openAiWire = provider is not ("copilot" or "anthropic" or "gemini");
        string? wire = openAiWire ? "completions" : null;
        if (openAiWire && settings.Count > 0 && settings[^1] is "responses" or "completions")
        {
            wire = settings[^1];
            settings.RemoveAt(settings.Count - 1);
        }
        string? endpoint = provider switch
        {
            "copilot" => null,
            "openai" => "https://api.openai.com/v1",
            "anthropic" => "https://api.anthropic.com",
            "gemini" => "https://generativelanguage.googleapis.com/v1beta",
            "ollama" when settings.Count == 0 => "http://127.0.0.1:11434/v1",
            "lmstudio" when settings.Count == 0 => "http://127.0.0.1:1234/v1",
            "azure" or "gateway" or "ollama" or "lmstudio" or "foundry-local" when settings.Count == 1
                => ValidateEndpoint(provider, settings[0]),
            "azure" or "gateway" or "foundry-local" => throw new InvalidDataException("Supply the approved API base URL before the optional wire format."),
            _ => throw new InvalidDataException($"Choose a provider: {Providers}.")
        };
        if (settings.Count > 1 || (settings.Count != 0 && provider is "copilot" or "openai" or "anthropic" or "gemini"))
            throw new InvalidDataException("This provider has a fixed endpoint. Check the optional wire format.");
        var profile = new ProviderProfile(slot, provider, model, endpoint, wire);
        if (model == "list" && !profile.Copilot && !profile.Local)
            throw new InvalidDataException("Supply a deployment or explicit model ID for this provider.");
        return profile;
    }

    private static string ValidateEndpoint(string provider, string text)
    {
        if (!Uri.TryCreate(text, UriKind.Absolute, out var url) || text.Length > 240
            || !Regex.IsMatch(text, @"\Ahttps?://[A-Za-z0-9.-]+(?::[0-9]+)?(?:/[A-Za-z0-9_-]+)*/?\z")
            || url.HostNameType is not (UriHostNameType.Dns or UriHostNameType.IPv4))
            throw new InvalidDataException("Use a plain API base without credentials, query, fragment or escape sequences.");
        bool allowed = provider switch
        {
            "azure" => url.Scheme == "https" && url.IsDefaultPort
                && Regex.IsMatch(url.Host, @"\A[a-z0-9-]+\.(openai\.azure\.com|services\.ai\.azure\.com)\z")
                && url.AbsolutePath.TrimEnd('/') == "/openai/v1",
            "gateway" => url.Scheme == "https" && !url.IsLoopback,
            _ => url.Host is "127.0.0.1" or "localhost" && url.AbsolutePath.TrimEnd('/') == "/v1"
        };
        if (!allowed) throw new InvalidDataException(provider switch
        {
            "azure" => "Use https://RESOURCE.openai.azure.com/openai/v1 or https://RESOURCE.services.ai.azure.com/openai/v1.",
            "gateway" => "Use a dedicated trusted HTTPS gateway, not a local or shared key.",
            _ => "Local providers require localhost or 127.0.0.1 with the server's port and /v1."
        });
        return url.AbsoluteUri.TrimEnd('/');
    }

    public static ProviderProfile FromShell(string slot)
    {
        string? selected = Environment.GetEnvironmentVariable($"WORKSHOP_{slot.ToUpperInvariant()}");
        if (selected is null && slot == "main" && Environment.GetEnvironmentVariable("WORKSHOP_MODEL") is { } legacy)
            return Parse(slot, "copilot", legacy);
        if (string.IsNullOrWhiteSpace(selected))
            throw new InvalidDataException($"No {slot} profile. Run setup first or explicitly choose scripted mode.");
        return Parse(slot, selected.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    internal string? Credential(Func<string, string?> read)
    {
        if (Copilot || Local) return null;
        if (Provider is "azure" or "gateway" && read(Prefix + "_TRUST") != Endpoint)
            throw new InvalidDataException($"Set {Prefix}_TRUST independently to the exact approved base URL (no trailing slash).");
        string? key = read(Prefix + "_KEY");
        if (string.IsNullOrWhiteSpace(key) || key.Any(char.IsWhiteSpace))
            throw new InvalidDataException($"Supply {Prefix}_KEY through a secure environment, not a command argument.");
        return key;
    }

    public async Task ListLocalModelsAsync(CancellationToken ct)
    {
        if (!Local) throw new InvalidDataException("Only loopback model catalogs are queried directly.");
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
        {
            Timeout = TimeSpan.FromSeconds(5), MaxResponseContentBufferSize = 256 * 1024
        };
        using var response = await http.GetAsync(Endpoint + "/models", ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidDataException("Local catalog unavailable. Check the server port or supply an explicit ID.");
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("data", out var data)
            || data.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Expected an OpenAI-style /v1/models catalog. Supply an explicit model ID.");
        var ids = data.EnumerateArray().Where(m => m.ValueKind == JsonValueKind.Object
                && m.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String)
            .Select(m => m.GetProperty("id").GetString()!).Where(ValidModel).Take(50).ToList();
        if (ids.Count == 0) throw new InvalidDataException("No usable local IDs returned. Check the server's available models.");
        Console.WriteLine($"Model IDs (no inference): {string.Join(", ", ids)}");
    }

#pragma warning disable MCPSDK001 // Named BYOK providers and model rows are experimental in 2.0.15.
    public void Configure(SessionOptionsBase options, Func<string, string?> read)
    {
        if (Model == "list") throw new InvalidDataException("Catalog only: select a real model with setup before sending.");
        options.GitHub.Capi = new() { Enabled = Copilot };
        if (Copilot)
        {
            options.Model = Model;
            return;
        }

        options.GitHub.FetchManagedSettings = false;
        options.Model = "selected";
        options.Inference.DefaultProvider = "workshop";
        options.Inference.Providers = [new NamedProviderConfig
        {
            Name = "workshop", BaseUrl = Endpoint!, WireApi = Wire, ApiKey = Credential(read),
            Type = Provider switch { "anthropic" => "anthropic", "gemini" => "google", _ => "openai" },
            AllowRequestRewrites = false
        }];
        options.Inference.Models = [new ProviderModelConfig
        {
            Id = "selected", Provider = "workshop", ModelId = Model, WireModel = Model
        }];
    }
#pragma warning restore MCPSDK001
}
