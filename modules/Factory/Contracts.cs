using System.Text.Json;
using System.Text.Json.Serialization;
using Checkout;

namespace Workshop.Factory;

public sealed record Check(int Cents, int Expected);
public sealed record Suite(Check[] Cases);
public sealed record Candidate(ShippingRule Rule, string? Source = null);
public sealed record TestPlan(Check[] Cases, string? Source = null);
public sealed record Observation(int Cents, int Actual);
public enum Story { Ship50, Above60 }

public static class Contracts
{
    private static readonly JsonSerializerOptions Strict = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        MaxDepth = 5
    };

    public static T Parse<T>(string json) where T : class =>
        JsonSerializer.Deserialize<T>(json, Strict) ?? throw new InvalidDataException("Empty artifact.");

    public static void Validate(Check[] cases, Story story = Story.Ship50)
    {
        if (cases.Length is < 3 or > 8 || cases.Any(c => c is null || c.Cents is < 0 or > 100000
            || c.Expected is not (0 or 495)))
            throw new InvalidDataException("Need 3..8 valid cases with shipping charges in cents.");
        var inputs = cases.Select(c => c.Cents).ToHashSet();
        int boundary = story == Story.Above60 ? 6000 : 5000;
        if (inputs.Count != cases.Length || !inputs.IsSupersetOf([boundary - 1, boundary, boundary + 1]))
            throw new InvalidDataException($"Need distinct cases including {boundary - 1}, {boundary} and {boundary + 1}.");
    }
}

public interface ITrack
{
    Story Story { get; }
    string Prompt(string name) => Lab.Prompt(name, Story == Story.Above60 ? "above60" : "story");
    string DeveloperPrompt { get; }
    string TesterPrompt { get; }
    Candidate ParseChange(string json);
    TestPlan ParseTests(string json);
    Task<Observation[]> ExerciseAsync(Candidate change, TestPlan tests, CancellationToken ct);
}
