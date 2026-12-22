namespace DaDebloater11;

public sealed record SetupPlan(string Name,GameProfile Level,AppBundle Bundle,string Reason,ulong Add=0)
{
    public static IReadOnlyList<SetupPlan> Choices { get; }=Array.AsReadOnly<SetupPlan>([
        new("General use",GameProfile.Light,AppBundle.Essentials,"Reduce welcome prompts and tips."),
        new("Gaming desktop",GameProfile.Light,AppBundle.Gaming,"Reduce offers and suggest disabling background replay. Keep it on if you save clips.",
            PresetSelection.Promotions | PresetSelection.QuickSelection("Recording")),
        new("Gaming laptop",GameProfile.Light,AppBundle.Gaming,"Reduce promotions while keeping capture and power settings.",PresetSelection.Promotions),
        new("Limited memory",GameProfile.Light,AppBundle.Essentials,"Reduce promotions. Include interface changes to reduce motion too.",
            PresetSelection.Promotions | PresetSelection.QuickSelection("Effects")),
        new("Development",GameProfile.Light,AppBundle.Development,"Reduce Explorer offers. Include interface changes to show file extensions.",
            PresetSelection.Bit(Preference.ExplorerPromos)|PresetSelection.Bit(Preference.HideExtensions)),
        new("Office",GameProfile.Light,AppBundle.Productivity,"Reduce promotions and keep recent documents.",PresetSelection.Promotions),
        new("Privacy",GameProfile.Medium,AppBundle.Essentials,"Review personalization and promotions. Check permissions separately in Windows Settings.",PresetSelection.Promotions)
    ]);

    public ulong Selection(GameProfile level)=>PresetSelection.Defaults(level) | (level==Level ? Add : 0);
    public static int Suggest(ulong bytes)=>bytes is >0 and <=8589934592UL ? 3 : 0;
}
