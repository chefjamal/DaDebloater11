using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    // Label on the left, value on the right, in one aligned table.
    void AddFacts(StackPanel panel,string title,string glyph,string tone,IEnumerable<Fact> facts)
    {
        var rows=facts.ToArray();
        if(rows.Length==0) return;
        AddSection(panel,title,glyph,tone);
        foreach(var fact in rows)
        {
            var value=Words(fact.Value,"Body");
            Grid.SetColumn(value,1);
            var label=Words(fact.Label);
            label.Margin=new Thickness(0,0,16,0);
            panel.Children.Add(new Border { Style=(Style)FindResource("Line"),Padding=new Thickness(0,8,8,8),Child=new Grid {
                ColumnDefinitions={ new() { Width=new GridLength(2,GridUnitType.Star) },new() { Width=new GridLength(3,GridUnitType.Star) } },Children={ label,value } } });
        }
    }

    static string GameLabel(string label)=>label switch
    {
        "GPU and driver"=>"Graphics and driver", "Device status codes"=>"Graphics device status (0 is fine)", "CPU efficiency classes"=>"Kinds of processor cores",
        "Overlay-capable tools"=>"Running apps that can show an overlay", "Last recorded boot"=>"Last recorded start of Windows", "Post-boot time"=>"Time until Windows settled",
        "Startup apps at boot"=>"Apps that started with Windows", _=>label
    };

    async void CheckGaming(object sender,RoutedEventArgs args)
    {
        var lab=model.Lab;
        if(!lab.Ready) return;
        await lab.Inspect();
        if(!IsVisible || lab.Hardware==null) return;
        var facts=lab.HardwareFacts.Where(f=>!f.Label.StartsWith("Cache files",StringComparison.Ordinal));
        var settings=new[]{Preference.GameMode,Preference.ReplayCapture}.Select(id=>new Fact(GameProfiles.Label(id),PersonalSettings.Current(id)));
        var panel=new StackPanel();
        AddFacts(panel,"Windows settings",Icons.Settings,"Info",settings);
        AddFacts(panel,"What to try",Icons.Tip,"Accent",lab.Advice);
        AddFacts(panel,"This PC",Icons.Chip,"Info",facts.Select(f=>f with { Label=GameLabel(f.Label) }));
        if(ReviewChanges("Gaming check","Nothing was changed. Try one change at a time, so you know what helped. The button opens the graphics page in Windows, where you can check hardware scheduling and variable refresh rate if your PC supports them.",
            [],"Open graphics settings",panel) && lab.CanOpenSettings)
            OpenTool(ToolDirectory.Items.Single(x=>x.Settings=="display-advancedgraphics"));
    }

    async void SampleGaming(object sender,RoutedEventArgs args)
    {
        var lab=model.Lab;
        if(!lab.Ready) return;
        lab.Duration=10;
        var previous=lab.LastSample;
        await lab.Measure();
        if(!IsVisible || previous==lab.LastSample) return;
        var panel=new StackPanel();
        AddFacts(panel,"Busiest programs",Icons.Speed,"Orange",lab.Top);
        AddFacts(panel,"What to try",Icons.Tip,"Accent",lab.Advice);
        AddFacts(panel,"About this check",Icons.Info,"Info",[new("Length, power and plan",lab.SampleSummary)]);
        ReviewChanges("Background CPU, 10 seconds","No program was stopped. 100% means one processor thread was fully busy, so a program can go above 100%.",[],"Done",panel);
        lab.RemoveLast(false,false);
        lab.Message("Background CPU check finished. Nothing was changed.");
    }

    async void FrameReview(object sender,RoutedEventArgs args)
    {
        var lab=model.Lab;
        while(lab.Ready && IsVisible)
        {
            var form=new StackPanel();
            var scenario=new TextBox { Text=lab.Workload,MaxLength=80,Margin=new Thickness(0,6,0,0) };
            var cache=new ComboBox { ItemsSource=lab.Caches,SelectedItem=lab.Cache,Margin=new Thickness(0,6,0,0),MinWidth=200,HorizontalAlignment=HorizontalAlignment.Left };
            var after=new CheckBox { Content="This file was recorded after my changes",IsChecked=lab.After,Margin=new Thickness(0,12,0,4) };
            System.Windows.Automation.AutomationProperties.SetName(scenario,"Scene and graphics settings");
            System.Windows.Automation.AutomationProperties.SetName(cache,"Shader cache");
            AddSection(form,"Next recording",Icons.Import,"Info");
            form.Children.Add(Words("Scene and graphics settings","CardTitle",4));
            form.Children.Add(Words("For example: city benchmark, high, 1440p"));
            form.Children.Add(scenario);
            form.Children.Add(Words("Shader cache","CardTitle",12));
            form.Children.Add(Words("Cold is the first run after a driver or game update. Warm is every run after that."));
            form.Children.Add(cache);
            form.Children.Add(after);
            if(lab.HasFrames)
            {
                var clear=new Button { Content="Clear these recordings",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,0) }.With(Icons.Clear);
                clear.Click+=(_,_)=>{
                    if(MessageBox.Show(Window.GetWindow(clear),"Forget the recordings in this comparison? Your CSV files stay on disk.",
                        "Clear recordings",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
                    lab.RemoveLast(true,true);
                    Window.GetWindow(clear).Close();
                };
                form.Children.Add(clear);
            }
            AddSection(form,"Results",Icons.Chart,"Orange");
            form.Children.Add(Words(lab.HasFrames ? $"{lab.Status}  ·  {lab.FrameCount}" : "No recordings yet. Import one from before your changes, then one from after."));
            if(lab.HasFrames)
            {
                AddMetrics(form,lab.FrameMetrics);
                AddFacts(form,"Recordings",Icons.List,"Info",[new("Last file",lab.FrameSummary),..lab.FrameHistory.Select((x,i)=>new Fact($"Recording {lab.FrameHistory.Count()-i}",x))]);
            }
            if(!ReviewChanges("Compare frame times","Record the same scene with PresentMon and import the CSV files. Use at least three files from before and three from after. The numbers show a difference, not its cause. They are forgotten when you close the app.",
                [],"Import CSV",form)) return;
            var file=new OpenFileDialog { Filter="PresentMon captures|*.csv" };
            if(file.ShowDialog(this)!=true) return;
            lab.Workload=scenario.Text;
            lab.Cache=(string)cache.SelectedItem;
            lab.After=after.IsChecked==true;
            await lab.Import(file.FileName,streams=>{
                var choices=new ComboBox { ItemsSource=streams,DisplayMemberPath=nameof(StreamOption.Label),SelectedIndex=0 };
                var panel=new StackPanel();
                panel.Children.Add(choices);
                return ReviewChanges("Choose what to compare","This file holds more than one recording. Only the one you choose is used.",[],"Use this one",panel)
                    ? choices.SelectedItem as StreamOption : null;
            });
        }
    }

    void AddMetrics(StackPanel panel,IEnumerable<Metric> metrics)
    {
        Border Row(string name,string before,string after,string note,string style)
        {
            var grid=new Grid();
            foreach(var width in new[]{ 1.4,.9,.9,2 }) grid.ColumnDefinitions.Add(new() { Width=new GridLength(width,GridUnitType.Star) });
            foreach(var (text,column) in new[]{ name,before,after,note }.Select((x,i)=>(x,i)))
            {
                var cell=Words(text,column==3 && style=="Body" ? "Small" : style);
                cell.Margin=new Thickness(0,0,12,0);
                cell.VerticalAlignment=VerticalAlignment.Center;
                Grid.SetColumn(cell,column);
                grid.Children.Add(cell);
            }
            return new() { Style=(Style)FindResource("Line"),Padding=new Thickness(0,8,0,8),Child=grid };
        }
        static string Number(double? value)=>value?.ToString("0.##") ?? "None yet";
        panel.Children.Add(Row("Measure","Before","After","What it means","Hint"));
        foreach(var m in metrics) panel.Children.Add(Row($"{m.Label} ({m.Unit})",Number(m.Before),Number(m.After),m.Note,"Body"));
    }
}
