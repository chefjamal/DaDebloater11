using System.Diagnostics;
using System.IO;
using DaDebloater11;

// Windows starts this with administrator rights. It starts the app's administrator step with clean variables and hands back its answer.
try
{
    var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"DaDebloater11 Desktop");
    if(!CleanStart.Accepts(args) || !string.Equals(Environment.ProcessPath,Path.Combine(folder,CleanStart.Starter),StringComparison.OrdinalIgnoreCase)) return 2;
    var start=new ProcessStartInfo(Path.Combine(folder,CleanStart.App)) { UseShellExecute=false,WorkingDirectory=Environment.SystemDirectory };
    start.Environment.Clear();
    foreach(var (name,value) in CleanStart.Variables()) start.Environment[name]=value;
    foreach(var argument in args) start.ArgumentList.Add(argument);
    using var step=Process.Start(start)!;
    step.WaitForExit();
    return step.ExitCode;
}
catch(Exception ex) when(ex is not OutOfMemoryException) { return 5; }
