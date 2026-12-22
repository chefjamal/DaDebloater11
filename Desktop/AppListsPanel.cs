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
        if(MessageBox.Show(Window.GetWindow(this),$"Replace the queue with these {apps.Length} selections for {operation}? Nothing will run yet.\n\n{preview}",
            "Load app list",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
        if(!StageQueue(apps)) return;
        Operation.SelectedIndex=(int)operation;
        Message.Text="Loaded for review. Check the list and scope before confirming.";
    }

    void RetryQueue(object sender,RoutedEventArgs args)=>ReviewList(retry,retryOperation);

    void ListMenu(object sender,RoutedEventArgs args)
    {
        if(!installing || busy || batch!=null) return;
        var menu=new ContextMenu {PlacementTarget=AppListsButton};
        foreach(var bundle in Enum.GetValues<AppBundle>())
        {
            var apps=AppLists.Bundle(bundle);
            var entry=new MenuItem {Header=$"{bundle} · {apps.Length}", ToolTip=string.Join(", ",apps.Select(a=>a.Name))};
            entry.Click+=(_,_)=>ReviewList(apps,PackageOperation.Install);
            menu.Items.Add(entry);
        }
        menu.Items.Add(new Separator());
        foreach(bool load in new[]{true,false})
        {
            var entry=new MenuItem {Header=load ? "Import install list…" : "Export selected IDs…",IsEnabled=load || selection.Count>0};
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
                        Message.Text="Saved IDs only. Import always prepares an install review.";
                    }
                }
                catch(Exception ex) when(ex is not OutOfMemoryException)
                { Message.Text="Choose a local app list with unique catalog IDs, or a new file for export."; }
            };
            menu.Items.Add(entry);
        }
        menu.IsOpen=true;
    }
}
