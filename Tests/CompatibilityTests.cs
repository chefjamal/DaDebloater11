using DaDebloater11;
using DaDebloater11.Maintenance;

internal static class CompatibilityTests
{
    internal static async Task Run(Action<string, bool> check, Snapshot pc)
    {
        check("Maintenance remains unenrolled", !Trust.Enrolled);
        check("Desktop excludes broker and simulator", new[] {typeof(App),typeof(Planner),typeof(WindowsScanner)}
            .All(t => t.Assembly.GetReferencedAssemblies().All(a =>
                a.Name is not ("DaDebloater11.Maintenance" or "Transactions" or "Tests"))));
        var editions = new[] { "Core", "CoreN", "CoreSingleLanguage", "Professional", "ProfessionalN",
            "ProfessionalEducation", "ProfessionalWorkstation", "Enterprise", "EnterpriseN", "Education", "EducationN" };
        foreach (var (build, release, home, enterprise) in new (int, string, DateOnly, DateOnly)[] {
            (26100,"24H2",new(2026,10,13),new(2027,10,12)),
            (26200,"25H2",new(2027,10,12),new(2028,10,10)),
            (26300,"26H2",new(2028,10,10),new(2029,10,9)),
            (28000,"26H1",new(2028,3,14),new(2029,3,13)) })
        {
            foreach (var edition in editions)
            {
                var sample = pc with { Build = build, Release = release, Edition = edition };
                var end = edition is "Enterprise" or "EnterpriseN" or "Education" or "EducationN" ? enterprise : home;
                check($"Support boundary {release} {edition}", Planner.Supported(sample,end) &&
                    !Planner.Supported(sample,end.AddDays(1)));
                check($"Architecture and client gates {release} {edition}",
                    !Planner.Supported(sample with { Client = false }, end) &&
                    !Planner.Supported(sample with { Architecture = "Arm64" }, end) &&
                    !Planner.Supported(sample with { Architecture = "X86" }, end));
            }
        }
        foreach (var sample in new[] { pc with { Managed = true }, pc with { Managed = null },
            pc with { Client = false }, pc with { Edition = "Unknown" }, pc with { Build = 99999 } })
        {
            var model = new Dashboard(new Fake(sample)) { Expert = true };
            await model.Scan();
            check("Expert respects device policy", !model.Lab.CanOpenSettings && !model.Tools.Personal &&
                model.Plan.All(d => d.Status == DaDebloater11.Outcome.Skipped));
        }
    }
}
