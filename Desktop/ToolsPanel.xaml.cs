using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace DaDebloater11;

public partial class ToolsPanel : UserControl
{
    SystemTools Model => (SystemTools)DataContext;
    ToolPage page;
    public static readonly DependencyProperty NarrowProperty = DependencyProperty.Register(nameof(Narrow), typeof(bool), typeof(ToolsPanel));
    public bool Narrow { get => (bool)GetValue(NarrowProperty); set => SetValue(NarrowProperty, value); }
    public ToolsPanel()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Narrow = ActualWidth < 700;
    }

    void QuickPrivacy(object sender, RoutedEventArgs e)
    {
        if (page == ToolPage.Privacy && Model.Personal && Window.GetWindow(this) is MainWindow shell)
            shell.ReviewPrivacy();
    }

    public void ShowPage(ToolPage selected)
    {
        page = selected;
        RefreshButton.Content = selected == ToolPage.Repairs ? "Check health" : "Refresh";
        Privacy.Visibility = selected == ToolPage.Privacy ? Visibility.Visible : Visibility.Collapsed;
        Network.Visibility = selected == ToolPage.Network ? Visibility.Visible : Visibility.Collapsed;
        Health.Visibility = selected == ToolPage.Health ? Visibility.Visible : Visibility.Collapsed;
        Repairs.Visibility = selected == ToolPage.Repairs ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
    }
    void Stop(object sender, RoutedEventArgs e) => Model.Cancel();
    async void Refresh(object sender, RoutedEventArgs e) => await Model.Load(page);
    async void Updates(object sender, RoutedEventArgs e) => await Model.CachedUpdates();
    void FixClick(object sender, RoutedEventArgs e)
    {
        if (page == ToolPage.Health && sender is FrameworkElement { DataContext: ToolRow row } && Window.GetWindow(this) is MainWindow shell) shell.ShowHealthFix(row);
    }
    void DismissClick(object sender, RoutedEventArgs e)
    {
        if (page == ToolPage.Health && sender is FrameworkElement { DataContext: ToolRow { Item: Fact fact } row } && (row.CanDismiss || row.Away)) Model.Dismiss(fact, !row.Away);
    }
    async void TestClick(object sender, RoutedEventArgs e) => await Model.Probe(plan =>
        MessageBox.Show(Window.GetWindow(this),
            $"{plan.Target.Disclosure}\n\nSend {plan.Count} small test messages (ICMP echo) to {plan.Target.Address} now?",
            "Start the connection test?", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes);
    void OpenPreference(object sender, RoutedEventArgs e)
    {
        if (!Model.Personal || !Model.Ready || sender is not Button { DataContext: PrivacyControl { CanReview: true } item } ||
            !Model.Controls.Contains(item)) return;
        try { Process.Start(new ProcessStartInfo(item.Destination) { UseShellExecute = true })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { Model.Notice("Windows could not open this settings page."); }
    }
}

// Plain words, icon and state for one row on the tool pages. Unknown readings keep their original text.
public sealed record ToolRow(string Title, string Text, string Glyph, string Tone = "Info", string State = "", string Mark = "", string StateTone = "Neutral",
    string? Tip = null, object? Item = null, bool Away = false)
{
    public sealed record AppLine(string Name, string State, string When, bool Blocked);
    public string Who { get; init; } = "";
    public AppLine[] Apps { get; init; } = [];
    public bool HasApps => Apps.Length > 0;
    public string AppCount => Apps.Length == 1 ? "1 app" : $"{Apps.Length} apps";

    public const string AppAccess = "What apps can use", Offers = "Ads and suggestions", Collected = "What Windows collects",
        Attention = "Needs a look", Fine = "Looks fine", Other = "Good to know", Gone = "Dismissed", InUse = "In use", Idle = "Not in use";
    // A failing drive stays in view. Everything else may be put away.
    public bool CanDismiss => Fixable && StateTone == "Warning";
    public static System.Collections.Immutable.ImmutableDictionary<string, string> Dismissed { get; set; } = System.Collections.Immutable.ImmutableDictionary<string, string>.Empty;
    // Event counts drop as days pass, so the latest event decides. Anything newer or different shows up again.
    public static string DismissMark(Fact fact) => fact.Value.IndexOf(" · latest ", StringComparison.Ordinal) is > 0 and var at ? fact.Value[at..] : fact.Value;
    static ToolRow Finding(Fact fact)
    {
        var row = Reading(fact);
        return row.CanDismiss && Dismissed.TryGetValue(fact.Label, out var mark) && mark == DismissMark(fact) ?
            row with { State = "Dismissed", Mark = Icons.Hide, StateTone = "Neutral", Away = true } : row;
    }
    public static IValueConverter From { get; } = new Map(value => Of(value));
    public static IValueConverter Note { get; } = new Map(value => Of(value).Text);
    public static IValueConverter Group { get; } = new Map(value => value switch
    {
        PrivacyControl { Topic: PrivacyTopic.Camera or PrivacyTopic.Microphone or PrivacyTopic.Location or PrivacyTopic.Account } => AppAccess,
        PrivacyControl { Topic: PrivacyTopic.Advertising or PrivacyTopic.Suggestions or PrivacyTopic.Notifications } => Offers,
        PrivacyControl => Collected,
        Adapter adapter => adapter.State == "Up" ? InUse : Idle,
        Fact fact when Of(fact).Away => Gone,
        _ => Of(value).StateTone switch { "Good" => Fine, "Warning" or "Error" => Attention, _ => Other }
    });
    public bool HasItem => Item != null;
    public bool Fixable => !Away && Item is Fact fact && StateTone is "Warning" or "Error" && HealthFix.For(fact.Label) != null;

    sealed class Map(Func<object, object> read) : IValueConverter
    {
        public object? Convert(object? value, Type type, object? parameter, System.Globalization.CultureInfo culture) => value == null ? null : read(value);
        public object ConvertBack(object? value, Type type, object? parameter, System.Globalization.CultureInfo culture) => Binding.DoNothing;
    }

    ToolRow Good(string state) => this with { State = state, Mark = Icons.Check, StateTone = "Good" };
    ToolRow Look(string state) => this with { State = state, Mark = Icons.Warning, StateTone = "Warning" };
    ToolRow Gray(string state) => this with { State = state, Mark = Icons.Help };

    public static ToolRow Of(object value) => value switch
    {
        PrivacyControl x => Privacy(x),
        Endpoint x => Target(x),
        Adapter x => Link(x),
        RepairGuide x => Repair(x),
        Fact x => Finding(x),
        string x => Entry(x),
        _ => new(value.ToString() ?? "", "", Icons.Info)
    };

    static ToolRow Privacy(PrivacyControl x)
    {
        var (glyph, text) = x.Topic switch
        {
            PrivacyTopic.Camera => (Icons.Camera, "Apps may use your camera. Keep it for video calls."),
            PrivacyTopic.Microphone => (Icons.Microphone, "Apps may use your microphone. Keep it for voice chat and calls."),
            PrivacyTopic.Location => (Icons.Location, "Apps may see where you are, for example for maps and weather."),
            PrivacyTopic.Account => (Icons.Person, "Apps may see details of your account, such as your name."),
            PrivacyTopic.Advertising => (Icons.Flag, "Lets apps show ads based on what you do. Turning it off does not remove ads."),
            PrivacyTopic.Suggestions => (Icons.Start, "Tips and app promotions in Start. Recent files are a separate choice."),
            PrivacyTopic.Notifications => (Icons.Bell, "Tips from Windows and messages from apps. Keep security alerts and reminders you rely on."),
            PrivacyTopic.Diagnostics => (Icons.Chart, "Optional data about this PC for Microsoft, and offers based on it. Leave required data on."),
            PrivacyTopic.Activity => (Icons.History, "What you did on this PC, where Windows still keeps it. Clearing it can remove it for good."),
            PrivacyTopic.Speech => (Icons.Cloud, "Uses online speech recognition to turn your voice into text. Dictation may need it."),
            PrivacyTopic.Typing => (Icons.Keyboard, "Words Windows learned from your typing. Clearing them cannot be undone."),
            _ => (Icons.Lock, x.Advice)
        };
        var now = DateTime.Now;
        var row = new ToolRow(x.Name, text, glyph, Tip: x.Advice, Item: x)
        {
            Who = x.Uses is { } uses ? AppUse.Summary(uses, now) : x.Topic switch
            {
                PrivacyTopic.Advertising => "Used by Store apps that show ads.",
                PrivacyTopic.Suggestions => "Used by Windows, in the Start menu.",
                PrivacyTopic.Notifications => "Used by Windows and every app that sends messages.",
                PrivacyTopic.Diagnostics => "Goes to Microsoft.",
                PrivacyTopic.Activity => "Used by Windows, to show what you did earlier.",
                PrivacyTopic.Speech => "Goes to Microsoft when you dictate or use voice typing.",
                PrivacyTopic.Typing => "Used by the keyboard, handwriting and word suggestions.",
                _ => ""
            },
            Apps = [.. (x.Uses ?? []).Select(u => new AppLine(u.Name, u.Allowed == false ? "Blocked" : u.Allowed == true ? "Allowed" : "Not decided", u.When(now), u.Allowed == false))]
        };
        if (x.Locked) return row with { Text = text + " A policy controls this, so ask your administrator.", State = "Set by a policy", Mark = Icons.Lock, StateTone = "Violet" };
        return x.State switch
        {
            "User preference allows access" => row with { State = "Allowed", Mark = Icons.View, StateTone = "Info" },
            "Preference on" => row with { State = "On", Mark = Icons.View, StateTone = "Info" },
            "User preference denies access" => row with { State = "Blocked", Mark = Icons.Blocked, StateTone = "Good" },
            "Preference off" => row with { State = "Off", Mark = Icons.Blocked, StateTone = "Good" },
            "Stored on this PC" => row with { State = "Stored here", Mark = Icons.History, StateTone = "Info" },
            "Nothing stored" => row with { State = "Nothing stored", Mark = Icons.Check, StateTone = "Good" },
            _ => row.Gray("Not set yet")
        };
    }

    static ToolRow Target(Endpoint x) => x.Id == Destination.Local ?
        new(x.Name, "Nothing leaves this PC. This only checks its own network software, not your internet.", Icons.Pc, State: "Stays on this PC") :
        new(x.Name, $"Goes over the internet to {x.Name} ({x.Address}). They and your network provider can see your IP address and the time.", Icons.Network, State: x.Address);

    public static ToolRow Result(PingReport r) =>
        r.Errors > 0 ? new($"This PC could not send {r.Errors} of {r.Replies.Length} messages", "Check your network adapter and its permissions. These messages do not count as lost.", Icons.Warning, "Warning") :
        r.Received == 0 ? new("No replies came back", "Some networks block this kind of test, so this does not prove that you are offline. Try opening a website.", Icons.Warning, "Warning") :
        r.Received < r.Sent ? new($"{r.Sent - r.Received} of {r.Sent} messages got no reply", "Try again with a cable before you blame a game server.", Icons.Warning, "Warning") :
        r.Target.Id == Destination.Local ? new($"This PC answered all {r.Sent} messages", "This only checks the network software on this PC, not your internet.", Icons.Check, "Good") :
        new($"All {r.Sent} messages came back from {r.Target.Name}", "This covers the route to this server only. Game servers can use another route.", Icons.Check, "Good");

    static ToolRow Link(Adapter x)
    {
        // Bluetooth and virtual adapters report themselves as Ethernet.
        bool blue = x.Name.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase), made = x.Name.StartsWith("vEthernet", StringComparison.Ordinal);
        var (glyph, kind) = blue ? (Icons.Bluetooth, "Bluetooth") : made ? (Icons.Layers, "Virtual adapter") : x.Type switch
        {
            "Wireless80211" => (Icons.Wifi, "Wi-Fi"),
            "Ethernet" or "GigabitEthernet" or "FastEthernetT" or "FastEthernetFx" => (Icons.Cable, "Ethernet"),
            "Ppp" or "Tunnel" => (Icons.Lock, "VPN or tunnel"),
            "Wwanpp" or "Wwanpp2" => (Icons.Phone, "Mobile network"),
            _ => (Icons.Network, "Other adapter")
        };
        var row = new ToolRow(x.Name, kind + (x.Megabits is > 0 ? $"  ·  {(x.Megabits >= 1000 ? $"{x.Megabits / 1000d:0.#} Gb/s" : $"{x.Megabits} Mb/s")} link" : ""), glyph, "Cyan");
        if (x.State != "Up") return row with { State = "Not in use" };
        row = row with { Item = x };
        if (!x.HasAddress) return (row with { Text = row.Text + ". No usable address. Check the connection settings (DHCP)." }).Look("No address");
        return (x.Gateways.IsEmpty ? row with { Text = row.Text + ". Local and virtual links may not need a router." } :
            x.Dns.IsEmpty ? row with { Text = row.Text + ". No DNS server. Check this if websites do not open." } : row).Good("Connected");
    }

    static ToolRow Repair(RepairGuide x)
    {
        var row = x.Kind switch
        {
            RepairKind.ImageScan => new ToolRow("Check the Windows repair files", "Looks for damage in the files Windows keeps for repairs. It can take several minutes.", Icons.Search,
                Tip: "Needs administrator rights and writes log files. It repairs nothing."),
            RepairKind.ImageRepair => new("Fix the Windows repair files", "Checks again, repairs only damage that Windows can repair, and then checks once more.", Icons.Tools, "Orange",
                Tip: "Uses files on this PC only. Missing files may need official Windows installation media. Changes cannot be undone one by one."),
            RepairKind.FileCheck => new("Check the system files", "Checks protected Windows files for damage. It replaces nothing.", Icons.Document,
                Tip: "Read the result and the CBS log. The exit code alone does not prove that the files are fine."),
            RepairKind.FileRepair => new("Fix the system files", "Checks the files first. Go on only when there are signs of damage and the repair files were checked.", Icons.Tools, "Orange",
                Tip: "Windows may replace protected files. Check again afterward and read the CBS log. Changes cannot be undone one by one."),
            _ => new(x.Title, x.Purpose, Icons.Tools, Tip: x.Limits)
        };
        return (x.ChangesFiles ? row with { State = "Changes files", Mark = Icons.Edit, StateTone = "Warning" } : row.Good("Only checks")) with { Item = x };
    }

    public static ToolRow Ready(string? block, Snapshot? pc, Health? health)
    {
        var row = new ToolRow("Is this PC ready for a repair?", "", Icons.Health);
        if (block == null) return (row with { Text = "The basic checks passed. This does not tell whether Windows is damaged." }).Good("Checks passed");
        if (pc == null) return (row with { Text = "This PC was not scanned yet. Press Scan PC on Home first." }).Gray("Not checked");
        if (health == null) return (row with { Text = "Not checked yet. Press Check health at the top." }).Gray("Not checked");
        return (row with { Text = block switch
        {
            "Unsupported or potentially managed device. Contact the administrator." => "This Windows version is not supported, or an organization may manage this PC. Ask your administrator.",
            "Restart pending. Save work and restart before servicing." => "Windows is waiting for a restart. Save your work and restart first.",
            "Reboot status unavailable." => "Windows did not say whether a restart is waiting.",
            "Confirm AC power before servicing." => "Connect the charger first.",
            "Confirm at least 10% available system drive space before servicing." => "At least 10% of the Windows drive must be free. Check it and free up space if needed.",
            _ => block
        } }).Look("Not ready");
    }

    public static ToolRow Checked(Health? health, string time)
    {
        if (health == null) return new("No result yet", "The check only reads. It changes nothing.", Icons.Health, Tip: time);
        int look = health.Findings.Count(x => Of(x).StateTone is "Warning" or "Error");
        const string note = "Errors from the last seven days stay listed after a fix. If a drive shows a warning, back up your files first.";
        return look == 0 ? new("Nothing here needs a look", note, Icons.Check, "Good", Tip: time) :
            new(look == 1 ? "1 thing needs a look" : $"{look} things need a look", note, Icons.Warning, "Warning", Tip: time);
    }

    public static string Updates(string value)
    {
        if (value == "Local Windows Update catalog unavailable.") return "Windows could not read its saved update list.";
        int end = value.IndexOf(" visible, uninstalled software updates", StringComparison.Ordinal);
        return end < 1 ? value : value[..end] switch { "0" => "No updates waiting in the saved list. It may be out of date.", "1" => "1 update waiting in the saved list. It may be out of date.",
            var count => $"{count} updates waiting in the saved list. It may be out of date." };
    }

    // Health findings and scan facts. Only states the readings name get a color.
    static ToolRow Reading(Fact x)
    {
        var (glyph, title) = x.Label switch
        {
            "Restart required" or "Reboot · servicing and updates" => (Icons.Restart, "Waiting restart"),
            "Power" or "Power source" => (Icons.Battery, "Power source"),
            "Low disk space" => (Icons.Storage, "Low disk space"),
            "Physical disk health" => (Icons.Storage, "Drive health"),
            "Devices with errors" => (Icons.Usb, "Devices with errors"),
            "Defender real-time" or "Defender real-time protection" => (Icons.Shield, "Virus protection"),
            "Hardware errors" => (Icons.Chip, "Hardware errors"),
            "Storage warnings" => (Icons.Storage, "Drive warnings"),
            "Unexpected shutdowns" => (Icons.Power, "Unexpected shutdowns"),
            "Update failures" => (Icons.Sync, "Failed Windows updates"),
            "Component integrity" => (Icons.Document, "Windows system files"),
            "Windows" => (Icons.Window, "Windows"),
            "Processor · cores · threads" => (Icons.Chip, "Processor, cores and threads"),
            "Graphics · driver" => (Icons.Display, "Graphics and driver"),
            "Device" => (Icons.Pc, "PC maker and model"),
            "Physical disks · media · bus" => (Icons.Storage, "Drives, type and connection"),
            "Domain, Entra or MDM" => (Icons.People, "Managed by an organization"),
            "Virtualization-based security" => (Icons.Lock, "Virtualization-based security"),
            "Power plan" => (Icons.Bolt, "Power plan"),
            "Startup · 64-bit Run keys" => (Icons.Play, "Startup entries found"),
            "CPU · 750 ms sample" => (Icons.Speed, "Processor use during the scan"),
            "Memory capacity" => (Icons.Memory, "Memory"),
            _ => (Icons.Info, x.Label)
        };
        var row = new ToolRow(title, x.Value, glyph, Tip: x.Label == title ? null : x.Label, Item: x);
        ToolRow Say(string text) => row with { Text = text };
        bool Starts(string part) => x.Value.StartsWith(part, StringComparison.Ordinal);
        if (x.Value == "Unavailable") return Say("Windows gave no answer.").Gray("Unknown");
        switch (x.Label)
        {
            case "Restart required" or "Reboot · servicing and updates":
                return Starts("Pending") ? Say("Windows is waiting for a restart. Save your work first.").Look("Restart needed") :
                    Starts("No flag") ? Say("Windows does not report a waiting restart.").Good("Not needed") : row;
            case "Power": return x.Value == "Battery" ? Say("This PC runs on battery.") : x.Value == "Plugged in" ? Say("This PC is plugged in.") : row;
            case "Low disk space": return Say("Less than 10% of the Windows drive is free. Free up some space.").Look("Low space");
            case "Physical disk health":
                var disks = x.Value.Split(Environment.NewLine);
                return disks.Any(d => d.EndsWith("Unhealthy · back up data", StringComparison.Ordinal)) ? row with { State = "Back up now", Mark = Icons.Error, StateTone = "Error" } :
                    disks.Any(d => d.EndsWith("Warning · back up data", StringComparison.Ordinal)) ? row.Look("Back up files") :
                    disks.All(d => d.EndsWith("· Healthy", StringComparison.Ordinal)) ? row.Good("Healthy") : row.Gray("Unknown");
            case "Devices with errors": return Starts("No nonzero") ? Say("Windows reports no device problems.").Good("None") : row.Look("Take a look");
            case "Defender real-time" or "Defender real-time protection":
                return x.Value == "Enabled" ? Say("Microsoft Defender checks files while you use the PC.").Good("On") :
                    Starts("Disabled") ? Say("Real-time checks by Microsoft Defender are off. Open Windows Security to see why.").Look("Off") : row;
            case "Hardware errors" or "Storage warnings" or "Unexpected shutdowns" or "Update failures":
                if (Starts("No matching")) return Say("None in the last seven days.").Good("None");
                int split = x.Value.IndexOf(" events · latest ", StringComparison.Ordinal);
                return split < 1 ? row : Say($"{x.Value[..split]} in the last seven days. Latest: {x.Value[(split + 17)..]}").Look("Take a look");
            case "Component integrity": return Say("Only a DISM or SFC check can tell whether files are damaged. This page does not run them.").Gray("Not checked");
            case "Domain, Entra or MDM":
                return x.Value == "Detected" ? Say("Yes. A company or school can control settings on this PC.") :
                    x.Value == "No enrollment detected" ? Say("No sign of a company or school managing this PC.") : row;
            case "Virtualization-based security": return x.Value == "Running" ? row.Good("On") : x.Value == "Configured" ? Say("Set up, but not running") : row;
            default: return row;
        }
    }

    // Log lines are "time    message".
    static ToolRow Entry(string line)
    {
        int cut = line.IndexOf("    ", StringComparison.Ordinal);
        var (time, text) = cut < 1 ? ("", line) : (line[..cut], line[(cut + 4)..].Replace("    ", " ", StringComparison.Ordinal));
        bool Has(string part) => text.Contains(part, StringComparison.OrdinalIgnoreCase);
        if (text.StartsWith("Preview · ", StringComparison.Ordinal)) text = "Scan result: " + text[10..];
        if (text.EndsWith("Exception", StringComparison.Ordinal) && !text.Contains(' ')) text = "Technical detail: " + text;
        bool problem = Has("failed") || Has("did not finish") || Has("could not") || Has("Technical detail");
        var glyph = problem ? Icons.Warning : Has("Stopped") || Has("Canceled") ? Icons.Stop : Has("Reading") ? Icons.Search : Has("Scan result") ? Icons.CheckList :
            Has("Last scan") ? Icons.Check : Has("Privacy") ? Icons.Lock : Has("Network") || Has("Connection") ? Icons.Network : Has("Health") ? Icons.Health : Has("update") ? Icons.Sync : Icons.Info;
        return new(text, DateTime.TryParse(time, out var at) ? $"{at:t}" : time, glyph, problem ? "Warning" : "Info", Tip: time);
    }
}
