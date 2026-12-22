using System.Buffers.Binary;
using System.Collections.Immutable;

namespace DaDebloater11;

// Preference numbers and the legacy profile ordering are persisted. Append new values only.
public static class PresetSelection
{
    public static ulong Promotions => Bit(Preference.Recommendations) | Bit(Preference.StartSuggestions) |
        Bit(Preference.SuggestedApps) | Bit(Preference.PromotedInstalls) | Bit(Preference.ManufacturerApps) |
        Bit(Preference.SystemSuggestions) | Bit(Preference.MoreOffers) | Bit(Preference.SettingsOffers) |
        Bit(Preference.IntroTips) | Bit(Preference.Tips) | Bit(Preference.Welcome) |
        Bit(Preference.LockScreenFacts) | Bit(Preference.SettingsTips) | Bit(Preference.FinishSetup) | Bit(Preference.SuggestedToasts) |
        Bit(Preference.ShareSuggestions) | Bit(Preference.PhoneSuggestions) | Bit(Preference.SearchHighlights);

    public static ulong Tracking => Bit(Preference.AdvertisingId) | Bit(Preference.TailoredOffers) |
        Bit(Preference.TrackLaunches) | Bit(Preference.TrackDocuments);

    // Only promotions and setup nags. Nothing here removes a feature, a reminder about safety or a personal choice of looks.
    public static ImmutableArray<Preference> Recommended { get; } =
    [
        Preference.SuggestedToasts,Preference.FinishSetup,Preference.Welcome,Preference.StartSuggestions,Preference.SystemSuggestions,
        Preference.SettingsOffers,Preference.SettingsTips,Preference.MoreOffers,Preference.LockScreenTips,Preference.LockScreenFacts,
        Preference.SearchHighlights,Preference.ShareSuggestions,Preference.PhoneSuggestions,Preference.ManufacturerApps,Preference.TailoredOffers,
        Preference.Tips,Preference.IntroTips,Preference.SpotlightIcon,Preference.AskCopilot
    ];

    public static ulong QuickSelection(string group) => group switch
    {
        "Offers"=>Promotions,
        "Explorer"=>Bit(Preference.ExplorerPromos)|Bit(Preference.RecentFiles)|Bit(Preference.FrequentFolders)|Bit(Preference.CloudFiles),
        "Effects"=>Bit(Preference.MenuAnimation)|Bit(Preference.ComboAnimation)|Bit(Preference.SmoothLists)|
            Bit(Preference.ClientAnimations)|Bit(Preference.Transparency)|Bit(Preference.DragContents)|Bit(Preference.TaskbarAnimations),
        "Recording"=>Bit(Preference.ReplayCapture),
        _=>throw new ArgumentOutOfRangeException(nameof(group))
    };

    public static bool Appearance(Preference id) => id is
        Preference.TaskView or Preference.MenuAnimation or Preference.ComboAnimation or Preference.SmoothLists or
        Preference.TaskbarCenter or Preference.TaskbarFlash or Preference.ShowDesktop or Preference.Tooltips or
        Preference.ClientAnimations or Preference.DragContents or Preference.Transparency or Preference.HideExtensions or
        Preference.HideHiddenFiles or Preference.LightApps or Preference.LightShell or Preference.WindowSnap or
        Preference.HideEndTask or Preference.AutoHideScrollbars or Preference.RecentFiles or Preference.FrequentFolders or
        Preference.CloudFiles or Preference.SnapSuggestions or Preference.AskCopilot or Preference.PhoneInStart or
        Preference.TaskbarAnimations or Preference.SpotlightIcon;

    public static ulong Bit(Preference id) => Enum.IsDefined(id) && (int)id < 64
        ? 1UL << (int)id : throw new InvalidDataException("Unknown preference.");

    public static ulong Defaults(GameProfile profile)
    {
        if (!GameProfiles.Debloating(profile)) throw new ArgumentOutOfRangeException(nameof(profile));
        ulong mask = Bit(Preference.IntroTips) | Bit(Preference.StartSuggestions) | Bit(Preference.SettingsOffers) |
            Bit(Preference.LockScreenFacts) | Bit(Preference.SettingsTips) | Bit(Preference.FinishSetup) |
            Bit(Preference.SuggestedToasts) | Bit(Preference.ShareSuggestions);
        foreach (var id in GameProfiles.Keys(profile)) mask |= Bit(id);
        if (profile is GameProfile.Medium or GameProfile.Heavy)
            mask |= Bit(Preference.TailoredOffers) | Bit(Preference.AdvertisingId) | Bit(Preference.TrackLaunches) |
                Bit(Preference.MoreOffers) | Bit(Preference.ManufacturerApps) |
                Bit(Preference.PromotedInstalls) | Bit(Preference.HideExtensions) |
                Bit(Preference.PhoneSuggestions) | Bit(Preference.SearchHighlights) | Bit(Preference.AskCopilot);
        if (profile == GameProfile.Heavy)
            mask |= Bit(Preference.RecentFiles) | Bit(Preference.FrequentFolders) | Bit(Preference.HideEndTask) |
                Bit(Preference.AutoHideScrollbars) | Bit(Preference.Transparency) | Bit(Preference.TaskbarCenter) | Bit(Preference.ReplayCapture) |
                Bit(Preference.StartAccountNotices) | Bit(Preference.CloudFiles) | Bit(Preference.SnapSuggestions) | Bit(Preference.PhoneInStart) |
                Bit(Preference.ExplorerPreload) | Bit(Preference.TaskbarAnimations) | Bit(Preference.SpotlightIcon) |
                Bit(Preference.GameBarController) | Bit(Preference.TrackDocuments);
        return mask;
    }

    // Settings with their own saved Undo. A preset leaves them alone, because one setting can only have one original.
    public static ulong ChangedAlone(IPreferenceStore store)
    {
        ulong mask = 0;
        foreach (var option in Preferences.Options) if (store.Backup(option.Id) != null) mask |= Bit(option.Id);
        return mask;
    }

    // Preview only. Never filter saved recovery data or a previously approved transaction.
    public static ulong Readable(GameProfile profile, ulong mask, Func<Preference,Choice> read)
    {
        foreach (var id in Resolve(profile,mask))
        {
            try { _ = read(id); }
            catch (InvalidDataException) { mask &= ~Bit(id); }
        }
        return mask;
    }

    public static ulong WithoutAppearance(ulong mask)
    {
        foreach (var option in Preferences.Options)
            if (Appearance(option.Id)) mask &= ~Bit(option.Id);
        return mask;
    }

    public static ImmutableArray<Preference> Resolve(GameProfile profile, ulong? mask)
    {
        if (mask == null) return GameProfiles.Keys(profile);
        if (!GameProfiles.Debloating(profile)) throw new InvalidDataException("Invalid preset.");
        var keys = ImmutableArray.CreateBuilder<Preference>();
        ulong remaining = mask.Value;
        foreach (var option in Preferences.Options.OrderBy(o => o.Id))
        {
            var bit = Bit(option.Id);
            if ((remaining & bit) == 0) continue;
            remaining &= ~bit;
            keys.Add(option.Id);
        }
        if (remaining != 0) throw new InvalidDataException("Unknown selection.");
        return keys.ToImmutable();
    }

    public static byte[] Encode(GameBackup record)
    {
        var originals = record.Originals.Select(x => (byte)x);
        if (record.Selection is not ulong mask) return [(byte)record.Profile, .. originals];
        byte[] bytes = [0xFF, (byte)record.Profile, .. new byte[8], .. originals];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(2), mask);
        return bytes;
    }

    public static GameBackup Decode(byte[] data)
    {
        if (data.Length < 2) throw new InvalidDataException();
        bool custom = data[0] == 0xFF;
        if (custom && data.Length <= 10) throw new InvalidDataException();
        var profile = (GameProfile)data[custom ? 1 : 0];
        ulong? mask = custom ? BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(2)) : null;
        var ids = Resolve(profile,mask);
        int start = custom ? 10 : 1;
        if (data.Length != ids.Length + start) throw new InvalidDataException();
        return new(profile,[.. data.Skip(start).Select(x => (Choice)x)],mask);
    }
}
