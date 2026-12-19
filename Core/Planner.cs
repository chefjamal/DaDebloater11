using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DaDebloater11;

public sealed record Snapshot(int Build, string Release, string Edition, bool Client, string Architecture,
    bool? Managed, double? Cpu, int? MemoryUsed, double? FreePercent, int? Startup,
    ImmutableArray<Fact> Facts, Inventory? Apps = null);
public sealed record Fact(string Label, string Value);
public interface IScanner
{
    Task<Snapshot> ScanAsync(CancellationToken cancellation);
}

public enum Probe { Startup, Storage, Memory, Cpu }
public enum Outcome { Review, Clear, Skipped }
public sealed record Rule(Probe Id, string Name, string Category, string Description, string Rationale,
    string Benefit, string Evidence, string Grade, string Risk, string Hardware, string Compatibility,
    string Recommended, int[] Builds, Probe[] Dependencies, Probe[] Conflicts, string Privilege,
    string Apply, string Verify, string Rollback, bool Reboot, string Reversibility);
public sealed record Decision(Rule Rule, Outcome Status, string Current, string Reason);

public static class Planner
{
    private static readonly JsonSerializerOptions Options = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        Converters = { new JsonStringEnumConverter<Probe>(allowIntegerValues: false) }
    };

    private static Rule[] Catalog()
    {
        using var stream = typeof(Planner).Assembly.GetManifestResourceStream("Core.catalog.json")!;
        return Parse(new StreamReader(stream).ReadToEnd());
    }

    internal static Rule[] Parse(string json)
    {
        var rules = JsonSerializer.Deserialize<Rule[]>(json, Options) ?? throw new JsonException();
        if (rules.Length == 0 || rules.Any(r => r is null)) throw new InvalidDataException();
        var index = rules.ToDictionary(r => r.Id);
        var ordered = new List<Rule>();
        var visiting = new HashSet<Probe>();
        void Visit(Rule r)
        {
            if (ordered.Contains(r)) return;
            if (!visiting.Add(r.Id)) throw new InvalidDataException("Dependency cycle");
            foreach (var id in r.Dependencies)
            {
                if (!index.TryGetValue(id, out var dependency)) throw new InvalidDataException("Unknown dependency");
                Visit(dependency);
            }
            visiting.Remove(r.Id);
            ordered.Add(r);
        }
        foreach (var r in rules)
        {
            if (!Enum.IsDefined(r.Id) || r.Privilege != "User" || r.Apply != "Unavailable" ||
                r.Verify != "Rescan" || r.Rollback != "None" || r.Reversibility != "ReadOnly" || r.Reboot ||
                r.Risk != (r.Id == Probe.Cpu ? "Experimental" : "Low") ||
                r.Builds.Length == 0 || r.Builds.Any(b => b is not (26100 or 26200 or 26300 or 28000)) ||
                r.Conflicts.Any(c => c == r.Id || !index.ContainsKey(c) || r.Dependencies.Contains(c)) ||
                typeof(Rule).GetProperties().Where(p => p.PropertyType == typeof(string))
                    .Any(p => string.IsNullOrWhiteSpace((string?)p.GetValue(r))) ||
                !Uri.TryCreate(r.Evidence, UriKind.Absolute, out var link) || link.Scheme != "https" ||
                link.Host is not ("learn.microsoft.com" or "support.microsoft.com"))
                throw new InvalidDataException("Unsafe catalog");
            Visit(r);
        }
        return ordered.ToArray();
    }

    public static bool Supported(Snapshot s, DateOnly today)
    {
        if (!s.Client || s.Architecture != "X64") return false;
        bool enterprise = s.Edition is "Enterprise" or "EnterpriseN" or "Education" or "EducationN";
        if (!enterprise && s.Edition is not ("Core" or "CoreN" or "CoreSingleLanguage" or
            "Professional" or "ProfessionalN" or "ProfessionalEducation" or "ProfessionalWorkstation")) return false;
        DateOnly end = (s.Build, s.Release) switch
        {
            (26100,"24H2") => enterprise ? new(2027,10,12) : new(2026,10,13),
            (26200,"25H2") => enterprise ? new(2028,10,10) : new(2027,10,12),
            (26300,"26H2") => enterprise ? new(2029,10,9) : new(2028,10,10),
            (28000,"26H1") => enterprise ? new(2029,3,13) : new(2028,3,14),
            _ => DateOnly.MinValue
        };
        return today <= end && end != DateOnly.MinValue;
    }

    public static Decision[] Preview(Snapshot s, bool expert) =>
        Evaluate(s, expert, Catalog(), DateOnly.FromDateTime(DateTime.Today));

    internal static Decision[] Evaluate(Snapshot s, bool expert, Rule[] rules, DateOnly today)
    {
        var results = new Dictionary<Probe, Decision>();
        foreach (var r in rules)
        {
            if (!expert && r.Id == Probe.Cpu) continue;
            (string current, bool? review) = r.Id switch
            {
                Probe.Startup when s.Startup is >= 0 => ($"{s.Startup} Run entries", s.Startup > 0),
                Probe.Storage when s.FreePercent is >= 0 and <= 100 => ($"{s.FreePercent:F1}% free", s.FreePercent < 10),
                Probe.Memory when s.MemoryUsed is >= 0 and <= 100 => ($"{s.MemoryUsed}% used", s.MemoryUsed >= 90),
                Probe.Cpu when s.Cpu is >= 0 and <= 100 => ($"{s.Cpu:F1}% busy", s.Cpu >= 80),
                _ => ("Unavailable", (bool?)null)
            };
            var block = !Supported(s,today) || !r.Builds.Contains(s.Build) ? "Unverified Windows configuration" :
                s.Managed != false ? "Management detected or unknown" :
                review is null ? "Missing measurement" :
                r.Dependencies.Any(id => !results.TryGetValue(id,out var d) || d.Status == Outcome.Skipped)
                    ? "Missing prerequisite" :
                results.Values.Any(d => d.Status == Outcome.Review &&
                    (r.Conflicts.Contains(d.Rule.Id) || d.Rule.Conflicts.Contains(r.Id))) ? "Conflicting review" : null;
            results.Add(r.Id, new(r, block != null ? Outcome.Skipped : review == true ? Outcome.Review : Outcome.Clear,
                current, block ?? (review == true ? r.Recommended : "No review suggested for this sample")));
        }
        return results.Values.ToArray();
    }
}
