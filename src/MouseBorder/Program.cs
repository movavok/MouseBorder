using System.Security.Principal;

namespace MouseBorder;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var identity = WindowsIdentity.GetCurrent();
        using var instance = new Mutex(true, $@"Local\MouseBorder.{identity.User!.Value}", out bool first);
        if (!first)
            return;

        ApplicationConfiguration.Initialize();
        try
        {
            using var tray = new TrayContext();
            Application.Run(tray);
        }
        finally
        {
            instance.ReleaseMutex();
        }
    }
}
