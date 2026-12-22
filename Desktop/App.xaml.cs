using System.Windows;
namespace DaDebloater11;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // The administrator step never opens the main window. It accepts compiled names only and asks again.
        if(e.Args.Length>0 && e.Args[0].StartsWith("--admin",StringComparison.Ordinal)) Environment.Exit(AdminStep(e.Args));
        base.OnStartup(e);
    }

    static int Once(OneWayAction action)
    {
        const string title="DaDebloater11 · Administrator";
        if(MessageBox.Show($"{action.Title}?\n\n{action.Detail}\n\nThis cannot be undone from the app.",title,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return 3;
        try { MessageBox.Show(OneWayActions.Run(action),title,MessageBoxButton.OK,MessageBoxImage.Information); return 0; }
        catch(Exception ex) when(ex is not OutOfMemoryException) { MessageBox.Show("This did not finish.\n\n"+ex.Message,title,MessageBoxButton.OK,MessageBoxImage.Warning); return 5; }
    }

    static int AdminStep(string[] args)
    {
        try
        {
            if(AdminTweaks.Enabled && TweakEngine.ParseOnce(args) is { } once) return Once(once);
            if(!AdminTweaks.Enabled || TweakEngine.ParseArguments(args) is not { } request) return 2;
            var high=request.Items.Where(t=>t.Risk=="High").ToArray();
            var text=(request.Undo ? "Undo these changes for everyone on this PC?" : "Make these changes for everyone on this PC?")+"\n\n"+
                string.Join('\n',request.Items.Take(25).Select(t=>"•  "+t.Title+(t.Risk=="High" ? "  (high risk)" : "")))+
                (request.Items.Length>25 ? $"\n•  and {request.Items.Length-25} more" : "")+
                (high.Length>0 && !request.Undo ? $"\n\n{high.Length} of these can expose this PC or stop features from working." : "")+
                (request.Undo ? "" : "\n\nWindows tries to make a restore point first. Undo stays available in the app.");
            if(MessageBox.Show(text,"DaDebloater11 · Administrator",MessageBoxButton.YesNo,high.Length>0 && !request.Undo ? MessageBoxImage.Warning : MessageBoxImage.Question,
                MessageBoxResult.No)!=MessageBoxResult.Yes) return 3;
            if(!request.Undo && !AdminTweaks.RestorePoint() && MessageBox.Show("Windows could not make a restore point. System Protection is probably off.\n\nContinue with only the app's own Undo?",
                "DaDebloater11 · Administrator",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return 3;
            var results=AdminTweaks.Run(request.Items,request.Undo);
            var failed=results.Where(r=>!r.Done).ToArray();
            if(failed.Length>0)
                MessageBox.Show("These did not change. Anything partly done was put back.\n\n"+string.Join('\n',failed.Take(15).Select(r=>
                    $"•  {request.Items.Single(t=>t.Key==r.Key).Title}: {r.Problem}")),"DaDebloater11 · Administrator",MessageBoxButton.OK,MessageBoxImage.Warning);
            return failed.Length==0 ? 0 : 4;
        }
        catch(Exception ex) when(ex is not OutOfMemoryException) { return 5; }
    }
}
