using Workshop;
using Workshop.Depth;

if (args is ["--story-server"]) return await StoryServer.ServeAsync();
if (args is not ([] or ["--scripted"]))
{
    Console.Error.WriteLine("10 is local only. Run without flags.");
    return 2;
}

return await Lab.RunAsync([], async (lab, ct) =>
{
    await Roles.RunAsync(lab, ct);
    await Storage.RunAsync(lab, ct);
});
