using System.ComponentModel;
using Microsoft.Win32;

namespace MouseBorder;

internal sealed class TrayContext : ApplicationContext
{
    private readonly Control dispatch = new();
    private readonly BorderOverlay border = new();
    private readonly ContextMenuStrip menu = new();
    private readonly NotifyIcon tray;
    private readonly Icon icon;
    private readonly ToolStripMenuItem enabled;
    private readonly ToolStripMenuItem startup;
    private readonly MwbMonitor monitor;
    private AppSettings settings;
    private SettingsForm? settingsForm;
    private bool disposed;

    internal TrayContext()
    {
        settings = AppSettings.Load();
        _ = dispatch.Handle;
        monitor = new MwbMonitor(dispatch, OnHandoff);

        enabled = new ToolStripMenuItem("Enabled", null, (_, _) => Apply(settings with { Enabled = !settings.Enabled }));
        startup = new ToolStripMenuItem("Start with Windows", null, (_, _) => Apply(settings with { StartWithWindows = !settings.StartWithWindows }));
        menu.Items.AddRange([
            enabled,
            new ToolStripMenuItem("Test border", null, (_, _) => ShowBorder(Cursor.Position)),
            new ToolStripMenuItem("Settings", null, (_, _) => OpenSettings()),
            startup,
            new ToolStripSeparator(),
            new ToolStripMenuItem("Exit", null, (_, _) => ExitThread()),
        ]);

        icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? (Icon)SystemIcons.Application.Clone();
        tray = new NotifyIcon { Icon = icon, Text = "MouseBorder", ContextMenuStrip = menu, Visible = true };
        SystemEvents.PowerModeChanged += PowerChanged;
        SystemEvents.SessionSwitch += SessionChanged;
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        UpdateChecks();

        if (settings.Enabled && !StartMonitor())
        {
            settings = settings with { Enabled = false };
            UpdateChecks();
        }
    }

    private void UpdateChecks()
    {
        enabled.Checked = settings.Enabled;
        startup.Checked = settings.StartWithWindows;
    }

    private bool Apply(AppSettings next)
    {
        bool monitorChanged = next.Enabled != settings.Enabled;
        if (monitorChanged && next.Enabled && !StartMonitor())
            return false;

        try
        {
            next.Save(next.StartWithWindows != settings.StartWithWindows);
        }
        catch (Exception error) when (AppSettings.IsStorageError(error))
        {
            if (monitorChanged && next.Enabled)
                monitor.Stop();
            Report($"Could not save settings: {error.Message}");
            return false;
        }

        if (monitorChanged && !next.Enabled)
        {
            monitor.Stop();
            border.Hide();
        }

        settings = next;
        UpdateChecks();
        return true;
    }

    private bool StartMonitor()
    {
        try
        {
            monitor.Start();
            return true;
        }
        catch (Win32Exception error)
        {
            monitor.Stop();
            enabled.Checked = false;
            Report($"Could not start switch detection: {error.Message}");
            return false;
        }
    }

    private void OpenSettings()
    {
        if (settingsForm is { IsDisposed: false })
        {
            settingsForm.Activate();
            return;
        }

        settingsForm = new SettingsForm(settings, edited => Apply(edited with { Enabled = settings.Enabled }));
        settingsForm.Show();
    }

    private void OnHandoff(Handoff handoff, Point point)
    {
        if (handoff == Handoff.Arrival)
            ShowBorder(point);
        else
            border.Hide();
    }

    private void ShowBorder(Point point)
    {
        try
        {
            border.Show(point, settings);
        }
        catch (Win32Exception error)
        {
            Report($"Could not show the border: {error.Message}");
        }
    }

    private void Report(string message)
    {
        tray.ShowBalloonTip(5000, "MouseBorder", message, ToolTipIcon.Warning);
    }

    private void PowerChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode is PowerModes.Suspend or PowerModes.Resume)
            QueueReset();
    }

    private void SessionChanged(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is SessionSwitchReason.SessionLock or SessionSwitchReason.SessionUnlock
            or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.ConsoleConnect)
            QueueReset();
    }

    private void DisplayChanged(object? sender, EventArgs e) => QueueReset();

    private void QueueReset()
    {
        try
        {
            dispatch.BeginInvoke(() =>
            {
                if (disposed)
                    return;

                border.Hide();
                monitor.Reset();
            });
        }
        catch (InvalidOperationException)
        {
            // Windows can deliver a final notification while the app is exiting.
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed)
        {
            disposed = true;
            SystemEvents.PowerModeChanged -= PowerChanged;
            SystemEvents.SessionSwitch -= SessionChanged;
            SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            settingsForm?.Dispose();
            monitor.Dispose();
            border.Dispose();
            tray.Dispose();
            menu.Dispose();
            icon.Dispose();
            dispatch.Dispose();
        }

        base.Dispose(disposing);
    }
}
