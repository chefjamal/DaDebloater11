using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class MainWindow
{
    static IEnumerable<string> Lines(IEnumerable<Fact> rows)=>rows.Select(x=>x.Label+"   ·   "+x.Value);

    async void CheckGaming(object sender,RoutedEventArgs args)
    {
        var lab=model.Lab;
        if(!lab.Ready) return;
        await lab.Inspect();
        if(!IsVisible || lab.Hardware==null) return;
        var facts=lab.HardwareFacts.Where(f=>!f.Label.StartsWith("Cache files",StringComparison.Ordinal));
        var settings=new[]{Preference.GameMode,Preference.ReplayCapture}.Select(id=>new Fact(GameProfiles.Label(id),PersonalSettings.Current(id)));
        if(ReviewChanges("Gaming check","Overlay detection shows running software. Check hardware scheduling and variable refresh rate in Graphics if supported. Test one change at a time.",
            Lines(settings.Concat(facts).Concat(lab.Advice)),"Review graphics ↗") && lab.CanOpenSettings)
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
        ReviewChanges("Background CPU · 10 seconds",lab.SampleSummary+"  Values are relative to one logical CPU. No programs were stopped.",
            Lines(lab.Top.Concat(lab.Advice)),"Done");
        lab.RemoveLast(false,false);
    }

    async void FrameReview(object sender,RoutedEventArgs args)
    {
        var lab=model.Lab;
        while(lab.Ready && IsVisible)
        {
            var form=new StackPanel();
            var scenario=new TextBox { Text=lab.Workload,MaxLength=80,Margin=new Thickness(0,4,0,8) };
            var cache=new ComboBox { ItemsSource=lab.Caches,SelectedItem=lab.Cache };
            var after=new CheckBox { Content="After changes",IsChecked=lab.After,Margin=new Thickness(0,10,0,8) };
            form.Children.Add(new TextBlock { Text="Scene and graphics settings" });
            form.Children.Add(scenario);
            form.Children.Add(new TextBlock { Text="Cache state" });
            form.Children.Add(cache);
            form.Children.Add(after);
            if(lab.HasFrames)
            {
                var clear=new Button { Content="Clear frame set",HorizontalAlignment=HorizontalAlignment.Left };
                clear.Click+=(_,_)=>{
                    if(MessageBox.Show(Window.GetWindow(clear),"Discard the captures in this session? Your CSV files stay on disk.",
                        "Clear frame set",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
                    lab.RemoveLast(true,true);
                    Window.GetWindow(clear).Close();
                };
                form.Children.Add(clear);
            }
            var lines=new List<string> { lab.Status,lab.FrameCount };
            if(lab.HasFrames)
            {
                lines.Add(lab.FrameSummary);
                lines.AddRange(lab.FrameMetrics.Select(m=>$"{m.Label} ({m.Unit})   {m.Before?.ToString("0.##")??"—"} → {m.After?.ToString("0.##")??"—"}    {m.Note}"));
                lines.AddRange(lab.FrameHistory);
            }
            if(!ReviewChanges("PresentMon · before → after","Import local CSV captures of the same scene. Aim for at least three per side. Results show differences, not their cause. This set lasts until exit.",
                lines,"Import CSV",form)) return;
            var file=new OpenFileDialog { Filter="PresentMon captures|*.csv" };
            if(file.ShowDialog(this)!=true) return;
            lab.Workload=scenario.Text;
            lab.Cache=(string)cache.SelectedItem;
            lab.After=after.IsChecked==true;
            await lab.Import(file.FileName,streams=>{
                var choices=new ComboBox { ItemsSource=streams,DisplayMemberPath=nameof(StreamOption.Label),SelectedIndex=0 };
                var panel=new StackPanel();
                panel.Children.Add(choices);
                return ReviewChanges("Choose one stream","Only this stream will be analyzed.",[],"Analyze",panel)
                    ? choices.SelectedItem as StreamOption : null;
            });
        }
    }
}
