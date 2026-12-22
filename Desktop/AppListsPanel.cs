using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

public partial class ActionsPanel
{
    Software[] retry=[];
    PackageOperation retryOperation;

    void ReviewList(Software[] apps,PackageOperation operation)
    {
        if(busy || !installing || batch!=null || apps.Length==0) return;
        var preview=string.Join("\n",apps.Take(10).Select(a=>$"• {a.Name} · {a.InstallKind}"));
        if(apps.Length>10) preview+=$"\n… and {apps.Length-10} more";
        if(MessageBox.Show(Window.GetWindow(this),$"Select these {apps.Length} apps to {operation switch { PackageOperation.Detect=>"check",_=>operation.ToString().ToLowerInvariant() }}? This replaces your current selection. Nothing starts yet.\n\n{preview}",
            "Load app list",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        if(!StageQueue(apps)) return;
        Operation.SelectedIndex=(int)operation;
        Show(Step.Ready,"List loaded. Review the selected apps before you confirm.");
    }

    void RetryQueue(object sender,RoutedEventArgs args)=>ReviewList(retry,retryOperation);

    void ListMenu(object sender,RoutedEventArgs args)
    {
        if(!installing || busy || batch!=null) return;
        var menu=new ContextMenu {PlacementTarget=AppListsButton};
        // A menu opens outside the window and would miss the light theme.
        menu.Resources.MergedDictionaries.Add(Window.GetWindow(this).Resources);
        foreach(var bundle in Enum.GetValues<AppBundle>())
        {
            var apps=AppLists.Bundle(bundle);
            var entry=Look.Item($"{bundle} · {apps.Length} apps",bundle switch { AppBundle.Gaming=>Icons.Game,AppBundle.Productivity=>Icons.Document,
                AppBundle.Development=>Icons.Code,AppBundle.Creative=>Icons.Colors,_=>Icons.Star });
            entry.ToolTip=string.Join(", ",apps.Select(a=>a.Name));
            entry.Click+=(_,_)=>ReviewList(apps,PackageOperation.Install);
            menu.Items.Add(entry);
        }
        menu.Items.Add(new Separator());
        foreach(bool load in new[]{true,false})
        {
            var entry=Look.Item(load ? "Open a saved list…" : selection.Count>0 ? "Save selected apps as a list…" : "Save as a list (select apps first)",load ? Icons.Import : Icons.Save);
            entry.IsEnabled=load || selection.Count>0;
            entry.Click+=(_,_)=>{
                try
                {
                    FileDialog dialog=load ? new OpenFileDialog() : new SaveFileDialog {FileName="My-apps.json"};
                    dialog.Filter="App list (*.json)|*.json";
                    if(dialog.ShowDialog(Window.GetWindow(this))!=true) return;
                    if(load) ReviewList(AppLists.Import(ReportFiles.ReadAppList(dialog.FileName)),PackageOperation.Install);
                    else
                    {
                        ReportFiles.Export(dialog.FileName,AppLists.Export(selection));
                        Show(Step.Done,"List saved. It holds only the IDs of the apps. You always review a list after opening it.");
                    }
                }
                catch(Exception ex) when(ex is not OutOfMemoryException)
                { Show(Step.Problem,"That did not work. Open a list that this app saved on this PC, or save under a new file name."); }
            };
            menu.Items.Add(entry);
        }
        menu.IsOpen=true;
    }
}
