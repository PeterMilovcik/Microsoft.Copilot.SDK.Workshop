using Workshop;
using Workshop.Factory;

if (args is ["--hybrid"] or ["--hybrid-scripted"])
    return await Lab.RunHybridAsync(args[0] == "--hybrid", SoftwareFactory.RunHybridAsync);

return await Lab.RunAsync(args, (lab, ct) => SoftwareFactory.RunAsync(lab, new RuleTrack(), ct));
