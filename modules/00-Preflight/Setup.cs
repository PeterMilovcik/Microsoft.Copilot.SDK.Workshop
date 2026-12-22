using Workshop;

internal static class Setup
{
    // The shell captures only the validated profile on stdout. No key is read here.
    public static int Select(string slot, string[] fields)
    {
        try
        {
            if (fields.Length == 0)
            {
                if (Console.IsInputRedirected)
                    throw new InvalidDataException("Noninteractive setup requires provider and model arguments.");
                Console.Error.WriteLine($"Choose {slot} inference. Non-secret settings only. No inference during setup.\n{ProviderProfile.Providers}");
                string provider = Prompt("Provider");
                var values = new List<string> { provider, Prompt("Model ID / Azure deployment ('list' for Copilot or local catalog)") };
                if (provider is "azure" or "gateway" or "foundry-local")
                    values.Add(Prompt("Approved base URL (Azure ends /openai/v1; Foundry Local ends /v1)"));
                if (provider is "ollama" or "lmstudio")
                {
                    string endpoint = Prompt("Loopback /v1 base URL (Enter for default)");
                    if (endpoint.Length != 0) values.Add(endpoint);
                }
                if (provider is not ("copilot" or "anthropic" or "gemini"))
                {
                    string wire = Prompt("Wire API: completions (Enter) or responses");
                    if (wire.Length != 0) values.Add(wire);
                }
                fields = values.ToArray();
            }
            var profile = ProviderProfile.Parse(slot, fields);
            Console.Error.WriteLine($"Selected {profile.Label}. Live runs require explicit opt-in; charges may apply.");
            Console.WriteLine(string.Join(' ', fields));
            return 0;
        }
        catch (InvalidDataException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    private static string Prompt(string text)
    {
        Console.Error.Write(text + ": ");
        return Console.ReadLine()?.Trim() ?? throw new InvalidDataException("Setup cancelled.");
    }
}
