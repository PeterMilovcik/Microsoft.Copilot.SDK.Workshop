using Workshop;
using Workshop.DockerLab;
using Workshop.Factory;

return await Lab.RunAsync(args, (lab, ct) => SoftwareFactory.RunAsync(lab, new CodeTrack(), ct));
