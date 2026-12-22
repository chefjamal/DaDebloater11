using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public sealed record PcLine(string Name,string Note);
public sealed record PcPart(string Label,string Glyph,string Tone,PcLine[] Lines)
{
    static readonly (string Label,string Title,string Glyph,string Tone)[] Looks=
    [
        ("Device","This PC",Icons.Pc,"Info"), ("CPU · cores / threads","Processor",Icons.Chip,"Info"), ("RAM","Memory",Icons.Memory,"Info"),
        ("Graphics · driver","Graphics",Icons.Game,"Violet"), ("Display · pixels / Hz","Display",Icons.Display,"Violet"), ("Drive","Storage",Icons.Storage,"Info"),
        ("Motherboard","Motherboard",Icons.Layers,"Info"), ("Windows","Windows",Icons.Window,"Info"), ("BIOS","BIOS",Icons.Settings,"Info"),
        ("Network","Network",Icons.Network,"Cyan"), ("Audio","Sound",Icons.Sound,"Rose"),
        ("Monitor","Monitor",Icons.Display,"Violet"), ("Mouse","Mouse",Icons.Mouse,"Orange"), ("Keyboard","Keyboard",Icons.Keyboard,"Orange"),
        ("Speakers and headsets","Speakers and headsets",Icons.Sound,"Rose"), ("Microphone","Microphone",Icons.Microphone,"Rose"), ("Webcam","Webcam",Icons.Camera,"Rose"),
        ("Game controller","Game controller",Icons.Game,"Violet"), ("Printer","Printer",Icons.Print,"Info"), ("Bluetooth device","Bluetooth device",Icons.Bluetooth,"Cyan")
    ];

    // Labels and the " · " separators come from Core/PcDisplay.cs. Anything unexpected is shown as it is.
    static PcLine Line(string label,string text)
    {
        var parts=text.Split('·',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
        string Rest(int from,string separator="  ·  ")=>string.Join(separator,parts.Skip(from));
        bool Number(int i)=>i<parts.Length && parts[i].All(char.IsAsciiDigit);
        if(parts.Length<2) return new(text.Trim(),"");
        return label switch
        {
            "CPU · cores / threads" when parts.Length==3 && Number(1) && Number(2) => new(parts[0],$"{parts[1]} cores, {parts[2]} threads"),
            "CPU · cores / threads" when parts.Length==2 && Number(1) => new(parts[0],$"{parts[1]} cores / threads"),
            "Windows" => new(string.Join(" ",parts[0].Split(' ',StringSplitOptions.RemoveEmptyEntries)),"Build "+Rest(1)),
            "Graphics · driver" => new(parts[0],"Driver "+Rest(1)),
            "Display · pixels / Hz" when parts.Length==4 && Number(1) && Number(2) && Number(3) => new($"{parts[1]} x {parts[2]}, {parts[3]} Hz",parts[0]),
            "RAM · module / MT/s" when Number(parts.Length-1) => new(string.Join(" ",parts[..^1]),parts[^1]+" MT/s"),
            "Device" or "Motherboard" or "BIOS" or "Network" or "Audio" when parts.Length==2 => new(parts[1],parts[0]),
            _ => new(parts[0],Rest(1))
        };
    }

    public static PcPart[] From(IEnumerable<Fact> facts)=>facts.Select(f=>(Fact:f,Look:Looks.FirstOrDefault(l=>l.Label==(f.Label.StartsWith("RAM",StringComparison.Ordinal) ? "RAM" : f.Label))))
        .GroupBy(x=>x.Look.Title ?? x.Fact.Label).Select(g=>(Look:g.First().Look,Part:new PcPart(g.Key,g.First().Look.Glyph ?? Icons.Info,g.First().Look.Tone ?? "Info",
            [..g.OrderBy(x=>x.Fact.Label!="RAM capacity").SelectMany(x=>x.Fact.Value.Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(v=>Line(x.Fact.Label,v)))])))
        .OrderBy(x=>x.Look.Label==null ? Looks.Length : Array.IndexOf(Looks,x.Look)).SelectMany(x=>Cards(x.Part)).ToArray();

    // One card for each thing, so every card has the same size. Memory modules belong to the total.
    static IEnumerable<PcPart> Cards(PcPart part) => part is { Label:"Memory",Lines: [{ Note:"" } total,_,..] } ?
        [part with { Lines=[total with { Note=string.Join("\n",part.Lines.Skip(1).Select(l=>l.Note.Length>0 ? $"{l.Name}, {l.Note}" : l.Name)) }] }] :
        part.Lines.Select(l=>part with { Lines=[l] });
}
public sealed record PlanChoice(PlanInfo Plan,string About,string State);

public partial class MainWindow
{
    PcDetails? pcDetails;
    bool readingPc;
    Guid displayedPower;
    PlanChange? savedPower;

    async void RefreshPc(object sender,RoutedEventArgs e)
    {
        if (readingPc || runningPreset || !model.Ready) return;
        pcDetails=null;
        Drivers.ItemsSource=null;
        ShowMissing("");
        await model.Scan();
        await LoadPage();
    }

    async Task LoadPc()
    {
        if (readingPc) return;
        readingPc=true;
        try
        {
            RefreshPlans();
            Specs.ItemsSource=PcPart.From(PcDisplay.Specs(model.Facts));
            if (pcDetails==null)
            {
                DriverCount.Text="Reading hardware and drivers…";
                pcDetails=await Task.Run(WindowsScanner.DeviceInfo).WaitAsync(TimeSpan.FromSeconds(35));
            }
            Specs.ItemsSource=PcPart.From(PcDisplay.Specs(model.Facts.Concat(pcDetails.Specs)).Distinct());
            var missing=pcDetails.Specs.FirstOrDefault(x=>x.Label=="Missing drivers")?.Value;
            ShowMissing(missing is null or "Unavailable" ? "" : "Windows has no driver for: "+string.Join(", ",missing.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)));
            ShowDrivers();
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { DriverCount.Text="Drivers could not be read. Press Refresh to try again."; }
        finally { readingPc=false; }
    }

    void ShowMissing(string text)
    {
        DriverIssues.Text=text;
        MissingDrivers.Visibility=text.Length>0 ? Visibility.Visible : Visibility.Collapsed;
    }
    void GoToDrivers(object sender,RoutedEventArgs e) => Nav.SelectedItem=DriverPage;

    void FitDriverTable(object sender,SizeChangedEventArgs e)
    {
        var shown=e.NewSize.Width>=640 ? Visibility.Visible : Visibility.Collapsed;
        Drivers.Columns[2].Visibility=Drivers.Columns[4].Visibility=shown;
    }

    void FindDrivers(object sender,TextChangedEventArgs e) => ShowDrivers();
    void ShowDrivers()
    {
        if (pcDetails==null || Drivers==null) return;
        string query=DriverSearch.Text.Trim();
        var named=PcDisplay.Drivers(pcDetails.Drivers).ToArray();
        var rows=named.Where(d=>$"{d.Device} {d.Manufacturer} {d.Provider} {d.Version} {d.Class}"
            .Contains(query,StringComparison.OrdinalIgnoreCase)).ToArray();
        DriverCount.Text=$"Installed drivers  ·  {(query.Length==0 ? "" : rows.Length+" of ")}{named.Length}"+(pcDetails.Partial ? "  ·  some could not be read" : "");
        NoDrivers.Visibility=rows.Length==0 ? Visibility.Visible : Visibility.Collapsed;
        Drivers.Visibility=rows.Length==0 ? Visibility.Collapsed : Visibility.Visible;
        Drivers.ItemsSource=rows;
    }

    static string AboutPlan(PlanInfo plan,Guid? copy) => plan.Id.ToString() switch
    {
        "381b4222-f694-41f0-9685-ff5bb260df2e" => "Fast when you need it, quiet when you do not. The right choice for most people.",
        "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c" => "Keeps the processor fast. Uses more power and can be warmer and louder.",
        "a1841308-3541-4fab-bc81-f71556f20b4a" => "Uses less power. The PC can feel slower.",
        _ when plan.Id==copy || plan.Id==PerformancePlans.Ultimate => "The most power and heat. Made for heavy work on a desktop.",
        _ => "Added by Windows, your PC maker or an app."
    };

    void RefreshPlans()
    {
        ActivatePower.IsEnabled=UndoPower.IsEnabled=CreatePower.IsEnabled=false;
        try
        {
            var list=WindowsScanner.Plans();
            displayedPower=WindowsScanner.CurrentPlan();
            savedPower=PersonalSettings.SavedPower;
            var active=list.Single(x=>x.Id==displayedPower);
            var copy=PersonalSettings.UltimateCopy;
            var choices=list.Select(p=>new PlanChoice(p,AboutPlan(p,copy),p.Id==displayedPower ? "In use" : "")).ToArray();
            Plans.ItemsSource=choices;
            Plans.SelectedItem=choices.Single(c=>c.Plan==active);
            bool available=CanUseApps && Nav.SelectedItem==InfoPage;
            ActivatePower.IsEnabled=available && savedPower==null;
            UndoPower.IsEnabled=available && savedPower!=null;
            CreatePower.IsEnabled=available && !list.Any(p=>p.Id==copy) && WindowsScanner.CanCreateUltimate();
            PowerNote.Text=!available ? "You can switch plans after a finished scan on a supported personal PC, in the portable app." :
                (savedPower!=null ? "Press Undo to go back to the plan you had. Then you can choose another one. " : "")+
                (CreatePower.IsEnabled ? "Adding Ultimate Performance does not switch to it. It can make the PC hotter and use more power." :
                "Ultimate Performance can only be added on a desktop with wall power that does not use Modern Standby, and only once.");
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { PowerNote.Text="Windows did not share its power plans. Press Refresh to try again."; }
    }

    async void PowerClick(object sender,RoutedEventArgs e)
    {
        if (!CanUseApps || Nav.SelectedItem!=InfoPage || sender is not Button { IsEnabled:true } || Plans.SelectedItem is not PlanChoice { Plan: var plan }) return;
        bool create=sender==CreatePower,undo=sender==UndoPower;
        var change=undo ? savedPower : new PlanChange(displayedPower,plan.Id);
        if (!create && (change==null || change.Original==change.Target)) { PowerResult.Text="This plan is already in use. Select another one first."; return; }
        if (!ReviewChanges("Power plan for all users",create ?
            "Create a separate Ultimate Performance plan. It will stay inactive until you activate it. Undo restores the previous active plan and keeps the new plan." :
            "Switch the active plan for this PC. Power use, noise and temperatures may rise. No gaming gain is guaranteed.",
            create ? [] : [undo ? $"Restore {change!.Original}" : $"{plan.Name} · {plan.Id}"],
            create ? "Add plan" : undo ? "Restore plan" : "Use this plan")) return;
        SetWorking(true);
        try
        {
            await Task.Run(()=> { if (create) PersonalSettings.CreateUltimatePlan(); else PersonalSettings.ChangePlan(change!,undo); });
            PowerResult.Text=create ? "Ultimate Performance was added. Select it and press Use this plan." : "Done. Windows now uses the plan marked In use.";
        }
        catch(Exception ex) when (ex is not OutOfMemoryException) { PowerResult.Text="This could not be confirmed. Check which plan is marked In use and whether Undo is available."; }
        finally { SetWorking(false); RefreshPlans(); }
    }
}
