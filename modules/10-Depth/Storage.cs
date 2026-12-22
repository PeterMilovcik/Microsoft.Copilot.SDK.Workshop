using Microsoft.Copilot;

namespace Workshop.Depth;

internal static class Storage
{
    public static async Task RunAsync(Lab lab, CancellationToken ct)
    {
        var store = new MemoryJournal();
        var storage = new SessionFsConfig
        {
            InitialWorkingDirectory = "/", SessionStatePath = "/session-state",
#pragma warning disable MCPSDK001 // SessionFs convention is a generated RPC enum.
            Conventions = Microsoft.Copilot.Rpc.SessionFsSetProviderConventions.Posix
#pragma warning restore MCPSDK001
        };
        var journal = new OwnedSession("North", Guid.NewGuid().ToString());
        SessionStateOptions Bind(string caller) => new()
        {
            CreateSessionFsProvider = session => session.SessionId == journal.For(caller)
                ? store : throw new UnauthorizedAccessException("Wrong session.")
        };
        string prompt = Lab.Prompt("brief");
        await using (var client = lab.NewClient(storage))
        {
            var create = lab.Configure(new CreateSessionOptions
            {
                SessionId = journal.For("North"), WorkingDirectory = "/",
                Tools = new() { AvailableTools = [] }, State = Bind("North")
            });
            await using var first = await client.CreateSessionAsync(create, ct);
            await Lab.AskAsync(first, prompt, ct);
        }
        if (store.JournalBytes == 0) throw new InvalidDataException("No journal in host storage.");
        Console.WriteLine($"SessionFs journal: {store.JournalBytes} bytes after first runtime ended.");
        try
        {
            journal.For("South");
            throw new InvalidDataException("Wrong tenant accepted.");
        }
        catch (UnauthorizedAccessException)
        {
            Console.WriteLine("South denied before storage or resume.");
        }

        string id = journal.For("North");
        int reads = store.JournalReads;
        await using var second = lab.NewClient(storage);
        var resume = lab.Configure(new ResumeSessionOptions
        {
            WorkingDirectory = "/", Tools = new() { AvailableTools = [] }, State = Bind("North")
        });
        await using var resumed = await second.ResumeSessionAsync(id, resume, ct);
        var events = await resumed.GetEventsAsync(ct);
        if (store.JournalReads <= reads || !events.OfType<UserMessageEvent>().Any(e => e.Data.Content == prompt)
            || !events.OfType<AssistantMessageEvent>().Any())
            throw new InvalidDataException("Replacement runtime did not read the original exchange from SessionFs.");
        Console.WriteLine("North recovered the exchange from host storage in a new runtime.");
    }
}
