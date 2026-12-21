using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MouseBorder;

internal sealed class MwbMonitor : IDisposable
{
    private const string ModuleName = "PowerToys.MouseWithoutBorders";
    private const string HelperName = "PowerToys.MouseWithoutBordersHelper";
    private const uint ObjectShow = 0x8002;
    private const uint ObjectHide = 0x8003;
    private const int MouseMove = 0x0200;
    private readonly Native.MouseHook mouseCallback;
    private readonly Native.WinEvent windowCallback;
    private readonly HandoffState state = new();
    private readonly Control dispatch;
    private readonly Action<Handoff, Point> changed;
    private readonly int session;
    private Rectangle primary;
    private Process? module;
    private nint mouseHook;
    private nint windowHook;
    private nint visibleDot;
    private int generation;
    private bool disposed;

    internal MwbMonitor(Control dispatch, Action<Handoff, Point> changed)
    {
        this.dispatch = dispatch;
        this.changed = changed;
        mouseCallback = OnMouse;
        windowCallback = OnWindow;
        using var current = Process.GetCurrentProcess();
        session = current.SessionId;
    }

    internal void Start()
    {
        if (mouseHook != 0)
            return;

        Reset();
        FindModule();
        mouseHook = Native.SetWindowsHookExW(14, mouseCallback, Native.GetModuleHandleW(0), 0);
        if (mouseHook == 0)
            throw new Win32Exception();

        windowHook = Native.SetWinEventHook(ObjectShow, ObjectHide, 0, windowCallback, 0, 0, 2);
    }

    internal void Reset()
    {
        generation++;
        visibleDot = 0;
        primary = Screen.PrimaryScreen?.Bounds ?? SystemInformation.VirtualScreen;
        state.Reset(Cursor.Position, primary, SystemInformation.VirtualScreen);
    }

    private unsafe nint OnMouse(int code, nint message, nint data)
    {
        // Observe what the remaining hook chain accepts; never consume or alter an event.
        nint result = Native.CallNextHookEx(0, code, message, data);
        if (code >= 0 && message == MouseMove)
        {
            var info = (Native.MouseInfo*)data;
            bool injected = (info->Flags & 1) != 0;
            if (!injected || info->ExtraInfo == 0)
                Queue(state.Observe(info->Position, injected, accepted: result == 0), info->Position);
        }

        return result;
    }

    private void OnWindow(nint hook, uint type, nint window, int objectId, int childId, uint thread, uint time)
    {
        if (objectId != 0 || childId != 0 || window == 0)
            return;

        // The controller shows FormDot on departure and hides it in MainFormDot on return.
        if (type == ObjectHide)
        {
            if (window == visibleDot)
            {
                visibleDot = 0;
                Queue(state.Arrive(), Cursor.Position);
            }
            return;
        }

        if (window == visibleDot || !Native.GetWindowRect(window, out var rect)
            || rect.Width is < 1 or > 8 || rect.Height is < 1 or > 8
            || Math.Abs(rect.Left - (primary.Left + (primary.Width / 2) - 3)) > 4
            || Math.Abs(rect.Top - 1) > 4)
            return;

        Native.GetWindowThreadProcessId(window, out uint id);
        try
        {
            using var owner = Process.GetProcessById((int)id);
            if (owner.ProcessName.Equals(HelperName, StringComparison.OrdinalIgnoreCase))
            {
                visibleDot = window;
                Queue(state.Depart(), Cursor.Position);
            }
        }
        catch (ArgumentException)
        {
            // The helper can exit while an out-of-context notification is queued.
        }
        catch (InvalidOperationException)
        {
        }
        catch (Win32Exception)
        {
            // Window ownership could not be resolved from this desktop.
        }
    }

    private void Queue(Handoff handoff, Point point)
    {
        if (handoff == Handoff.None)
            return;

        int queuedGeneration = generation;
        dispatch.BeginInvoke(() =>
        {
            if (generation != queuedGeneration || disposed)
                return;

            if (FindModule())
                changed(handoff, point);
            else
                Reset();
        });
    }

    private bool FindModule()
    {
        try
        {
            if (module is { HasExited: false })
                return true;
        }
        catch (Win32Exception)
        {
            // Try a new snapshot if the old handle cannot be queried.
        }

        module?.Dispose();
        module = null;
        bool present = false;
        Process[] candidates;
        try
        {
            candidates = Process.GetProcessesByName(ModuleName);
        }
        catch (Win32Exception)
        {
            return false;
        }
        foreach (var candidate in candidates)
        {
            try
            {
                if (module is null && candidate.SessionId == session)
                {
                    present = true;
                    if (!candidate.HasExited)
                        module = candidate;
                }
            }
            catch (Win32Exception)
            {
                // An elevated instance might deny access to its process handle. The
                // session's process snapshot still establishes that MWB is present.
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                if (candidate != module)
                    candidate.Dispose();
            }
        }

        if (module is { } current)
        {
            try
            {
                current.Exited += ModuleExited;
                current.EnableRaisingEvents = true;
            }
            catch (Win32Exception)
            {
            }
            catch (InvalidOperationException)
            {
            }
            return true;
        }

        return present;
    }

    private void ModuleExited(object? sender, EventArgs e)
    {
        try
        {
            dispatch.BeginInvoke(() =>
            {
                if (!disposed && ReferenceEquals(sender, module))
                {
                    Reset();
                    changed(Handoff.Departure, Point.Empty);
                }
            });
        }
        catch (InvalidOperationException)
        {
            // Shutdown can destroy the dispatch handle while the wait completes.
        }
    }

    internal void Stop()
    {
        generation++;
        if (mouseHook != 0)
        {
            Native.UnhookWindowsHookEx(mouseHook);
            mouseHook = 0;
        }

        if (windowHook != 0)
        {
            Native.UnhookWinEvent(windowHook);
            windowHook = 0;
        }

        module?.Dispose();
        module = null;
    }

    public void Dispose()
    {
        disposed = true;
        Stop();
    }
}
