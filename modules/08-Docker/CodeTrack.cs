using System.Globalization;
using System.Text.RegularExpressions;
using Checkout;
using Workshop.Factory;

namespace Workshop.DockerLab;

public sealed class CodeTrack : ITrack
{
    private sealed record Artifact(string Source);
    public Story Story => Story.Ship50;
    public string DeveloperPrompt => "code";
    public string TesterPrompt => "tests";

    // Accept only two small C# productions, not arbitrary class members or a model-supplied project.
    private const string Number = @"(0|[1-9][0-9]{0,5})";
    private const string Call = @"Check\s*\(\s*" + Number + @"\s*,\s*(0|495)\s*\)\s*;\s*";
    private static readonly Regex Method = new(
        @"\Astatic\s+bool\s+Free\s*\(\s*int\s+cents\s*\)\s*=>\s*cents\s*(>=|>)\s*" + Number + @"\s*;\z",
        RegexOptions.NonBacktracking);
    private static readonly Regex Tests = new(
        @"\Astatic\s+void\s+Tests\s*\(\s*\)\s*\{\s*(?:" + Call + @")+\}\z", RegexOptions.NonBacktracking);

    public Candidate ParseChange(string json) => ReadMethod(Contracts.Parse<Artifact>(json).Source);
    public TestPlan ParseTests(string json) => ReadTests(Contracts.Parse<Artifact>(json).Source);

    private static string Normalize(string? source)
    {
        if (string.IsNullOrWhiteSpace(source) || source.Length > 2048
            || source.Any(c => (c < ' ' || c > '~') && c is not ('\t' or '\r' or '\n')))
            throw new InvalidDataException("Missing, oversized or non-ASCII source.");
        return source.Trim();
    }

    private static Candidate ReadMethod(string? source)
    {
        var code = Normalize(source);
        var match = Method.Match(code);
        if (!match.Success) throw new InvalidDataException("Only the specified Free method is permitted.");
        var rule = new ShippingRule(int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture), match.Groups[1].Value);
        rule.Validate();
        return new Candidate(rule, code);
    }

    private static TestPlan ReadTests(string? source)
    {
        var code = Normalize(source);
        if (!Tests.IsMatch(code)) throw new InvalidDataException("Only the specified Tests method and Check calls are permitted.");
        var cases = Regex.Matches(code, Call, RegexOptions.NonBacktracking)
            .Select(m => new Check(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture),
                int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))).ToArray();
        Contracts.Validate(cases);
        return new TestPlan(cases, code);
    }

    public async Task<Observation[]> ExerciseAsync(Candidate change, TestPlan tests, CancellationToken ct)
    {
        if (ReadMethod(change.Source).Rule != change.Rule || !ReadTests(tests.Source).Cases.SequenceEqual(tests.Cases))
            throw new InvalidDataException("Source and reviewed artifacts differ.");
        Instructor.Review(tests);
        string stdout = await DockerRunner.RunAsync(change, tests, ct);
        return Decode(stdout, change, tests);
    }

    public static Observation[] Decode(string stdout, Candidate change, TestPlan tests)
    {
        var checks = tests.Cases.Concat(Instructor.Checks).ToArray();
        string[] rows = stdout.ReplaceLineEndings("\n").Split('\n');
        if (rows.Length != checks.Length + 2 || rows[^2] != "END" || rows[^1] != "")
            throw new InvalidDataException("Missing or extra container output.");
        var observations = new List<Observation>();
        for (int i = 0; i < checks.Length; i++)
        {
            var (cents, expected) = checks[i];
            string owner = i < tests.Cases.Length ? "T" : "I";
            var fields = rows[i].Split(':');
            if (fields.Length != 5 || fields[3] is not ("0" or "495"))
                throw new InvalidDataException($"Malformed observation at row {i + 1}.");
            int actual = int.Parse(fields[3], CultureInfo.InvariantCulture);
            // Independently cross-check the report using the trusted interpreter, never host-compile C#.
            if (actual != Shipping.Quote(cents, change.Rule)
                || rows[i] != $"{owner}:{cents}:{expected}:{actual}:{(actual == expected ? "PASS" : "FAIL")}")
                throw new InvalidDataException($"Inconsistent container evidence at row {i + 1}.");
            observations.Add(new Observation(cents, actual));
        }
        return observations.ToArray();
    }
}
