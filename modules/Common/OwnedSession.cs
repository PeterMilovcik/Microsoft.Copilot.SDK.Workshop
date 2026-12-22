namespace Workshop;

// The host records the owner when creating a session. A session ID alone is not authorization.
public sealed class OwnedSession(string owner, string id)
{
    public string For(string caller) => caller == owner
        ? id : throw new UnauthorizedAccessException("Caller does not own the requested journal.");
}
