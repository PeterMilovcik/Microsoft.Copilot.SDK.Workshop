using System.Collections.Concurrent;
using System.Text;
using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;

namespace Workshop.Depth;

// One session, text only. Virtual paths are dictionary keys, never host file names.
#pragma warning disable MCPSDK001 // SessionFs metadata types are generated RPC contracts.
internal sealed class MemoryJournal : SessionFsProvider
{
    private readonly ConcurrentDictionary<string, string> files = new();
    private readonly ConcurrentDictionary<string, bool> folders = new();
    private int reads;
    public int JournalReads => Volatile.Read(ref reads);
    public int JournalBytes => files.Where(p => p.Key.EndsWith("/events.jsonl", StringComparison.Ordinal))
        .Sum(p => Encoding.UTF8.GetByteCount(p.Value));

    protected override Task<string> ReadFileAsync(string path, CancellationToken ct)
    {
        if (!files.TryGetValue(path, out var content)) throw new FileNotFoundException();
        if (path.EndsWith("/events.jsonl", StringComparison.Ordinal)) Interlocked.Increment(ref reads);
        return Task.FromResult(content);
    }

    protected override Task WriteFileAsync(string path, string content, int? mode, CancellationToken ct)
    {
        files[path] = content;
        return Task.CompletedTask;
    }

    protected override Task AppendFileAsync(string path, string content, int? mode, CancellationToken ct)
    {
        files.AddOrUpdate(path, content, (_, old) => old + content);
        return Task.CompletedTask;
    }

    protected override Task<bool> ExistsAsync(string path, CancellationToken ct) =>
        Task.FromResult(files.ContainsKey(path) || folders.ContainsKey(path) || path == "/");

    protected override Task<SessionFsStatResult> StatAsync(string path, CancellationToken ct)
    {
        bool file = files.TryGetValue(path, out var text);
        if (!file && !folders.ContainsKey(path) && path != "/") throw new FileNotFoundException();
        return Task.FromResult(new SessionFsStatResult
        {
            IsFile = file, IsDirectory = !file, Size = Encoding.UTF8.GetByteCount(text ?? ""),
            Birthtime = DateTimeOffset.UnixEpoch, Mtime = DateTimeOffset.UnixEpoch
        });
    }

    protected override Task MakeDirectoryAsync(string path, bool recursive, int? mode, CancellationToken ct)
    {
        folders[path] = true;
        return Task.CompletedTask;
    }

    protected override Task<IList<string>> ReadDirectoryAsync(string path, CancellationToken ct) =>
        Task.FromResult<IList<string>>(Children(path).Select(e => e.Name).ToList());

    protected override Task<IList<SessionFsReaddirWithTypesEntry>> ReadDirectoryWithTypesAsync(string path, CancellationToken ct) =>
        Task.FromResult(Children(path));

    private IList<SessionFsReaddirWithTypesEntry> Children(string path)
    {
        string prefix = path.TrimEnd('/') + "/";
        return files.Keys.Concat(folders.Keys).Where(k => k.StartsWith(prefix, StringComparison.Ordinal)
            && k.Length > prefix.Length && !k[prefix.Length..].Contains('/'))
            .Select(k => new SessionFsReaddirWithTypesEntry
            {
                Name = k[prefix.Length..],
                Type = files.ContainsKey(k) ? SessionFsReaddirWithTypesEntryType.File : SessionFsReaddirWithTypesEntryType.Directory
            }).ToList();
    }

    protected override Task RemoveAsync(string path, bool recursive, bool force, CancellationToken ct)
    {
        if (recursive) throw new NotSupportedException("Recursive deletion is not part of this lab.");
        if (!files.TryRemove(path, out _) && !folders.TryRemove(path, out _) && !force)
            throw new FileNotFoundException();
        return Task.CompletedTask;
    }

    protected override Task RenameAsync(string src, string dest, CancellationToken ct)
    {
        if (!files.TryRemove(src, out var text)) throw new FileNotFoundException();
        files[dest] = text;
        return Task.CompletedTask;
    }
}
#pragma warning restore MCPSDK001
