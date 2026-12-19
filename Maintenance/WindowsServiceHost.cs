using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Windows;
using static DaDebloater11.Maintenance.Protocol;

namespace DaDebloater11.Maintenance;

internal sealed class WindowsServiceHost(NamedPipeServerStream pipe) : IServiceHost
{
    public async Task Check()
    {
        Trust.Self(true);
        var pc = await Platform.Scan();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var health = await new WindowsScanner().HealthAsync(limit.Token).WaitAsync(limit.Token);
        Require(RepairPolicy.Block(pc, health, DateOnly.FromDateTime(DateTime.UtcNow)) == null);
        using var client = Trust.CheckClient(pipe);
    }

    public bool Confirm(RepairGuide guide, bool write)
    {
        string prompt = !write ? "Start verification now? A repair requires separate approval." :
            (guide.Kind == RepairKind.FileRepair ? "Confirm that the latest SFC verification in Windows\\Logs\\CBS\\CBS.log shows integrity violations. " :
            "DISM reports repairable corruption. ") +
            "Confirm you have a recent, verified independent backup. System Restore alone may be insufficient. Repair Windows now?";
        return MessageBox.Show($"{guide.Purpose}\n\n{guide.Limits}\n\n{prompt}", guide.Title, MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }
    public IDisposable RestorePoint() => new RestorePoint();

    public void Files(bool repair)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sfc.exe"))
        {
            WorkingDirectory = Environment.SystemDirectory,
            UseShellExecute = false
        };
        start.ArgumentList.Add(repair ? "/scannow" : "/verifyonly");
        using var process = Process.Start(start) ?? throw new IOException();
        process.WaitForExit();
        Require(process.ExitCode == 0);
    }

    const string Library = "dismapi.dll";
    [DllImport(Library, ExactSpelling = true)] static extern int DismInitialize(int level, nint log, nint scratch);
    [DllImport(Library, ExactSpelling = true, CharSet = CharSet.Unicode)] static extern int DismOpenSession(string image, nint windows, nint drive, out uint session);
    [DllImport(Library, ExactSpelling = true)] static extern int DismCheckImageHealth(uint session, bool scan, nint cancel, nint callback, nint data, out ImageCondition state);
    [DllImport(Library, ExactSpelling = true)] static extern int DismRestoreImageHealth(uint session, nint sources, uint count, bool limitAccess, nint cancel, nint callback, nint data);
    [DllImport(Library, ExactSpelling = true)] static extern int DismCloseSession(uint session);
    [DllImport(Library, ExactSpelling = true)] static extern int DismShutdown();

    static T Session<T>(Func<uint, T> operation)
    {
        Require(DismInitialize(1, 0, 0) == 0);
        try
        {
            Require(DismOpenSession("DISM_{53BFAE52-B167-4E2F-A258-0A37B57FF845}", 0, 0, out uint session) == 0);
            try { return operation(session); }
            finally { Require(DismCloseSession(session) == 0); }
        }
        finally { Require(DismShutdown() == 0); }
    }

    public ImageCondition Scan() => Session(session =>
    {
        Require(DismCheckImageHealth(session, true, 0, 0, 0, out var state) == 0 && Enum.IsDefined(state));
        return state;
    });

    public bool Restore() => Session(session =>
    {
        using var policies = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies");
        Require(policies != null && !policies.GetSubKeyNames().Contains("Servicing", StringComparer.OrdinalIgnoreCase));
        var result = DismRestoreImageHealth(session, 0, 0, true, 0, 0, 0);
        Require(result is 0 or 3010);
        return result == 3010;
    });
}
