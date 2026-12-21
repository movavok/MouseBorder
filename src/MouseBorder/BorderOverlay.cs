using System.ComponentModel;

namespace MouseBorder;

internal sealed class BorderOverlay : IDisposable
{
    private readonly System.Windows.Forms.Timer timer = new();
    private readonly Strip[] strips = [new(), new(), new(), new()];
    private long hideAt;

    internal BorderOverlay() => timer.Tick += (_, _) => Expire();

    internal void Show(Point position, AppSettings settings)
    {
        Rectangle bounds = Screen.FromPoint(position).Bounds;
        int t = Math.Min(settings.Thickness, Math.Min(bounds.Width, bounds.Height) / 2);
        int middle = bounds.Height - (2 * t);
        var color = ColorTranslator.FromHtml(settings.Color);
        byte alpha = (byte)Math.Round(settings.Opacity * 255 / 100.0);

        timer.Stop();
        try
        {
            strips[0].Show(new(bounds.Left, bounds.Top, bounds.Width, t), color, alpha);
            strips[1].Show(new(bounds.Left, bounds.Bottom - t, bounds.Width, t), color, alpha);
            strips[2].Show(new(bounds.Left, bounds.Top + t, t, middle), color, alpha);
            strips[3].Show(new(bounds.Right - t, bounds.Top + t, t, middle), color, alpha);
        }
        catch (Win32Exception)
        {
            Hide();
            throw;
        }

        timer.Interval = settings.Duration * 1000;
        hideAt = Environment.TickCount64 + timer.Interval;
        timer.Start();
    }

    private void Expire()
    {
        long remaining = hideAt - Environment.TickCount64;
        if (remaining <= 0)
            Hide();
        else
            timer.Interval = (int)remaining;
    }

    internal void Hide()
    {
        timer.Stop();
        foreach (var strip in strips)
            strip.Hide();
    }

    public void Dispose()
    {
        timer.Dispose();
        foreach (var strip in strips)
            strip.DestroyHandle();
    }

    private sealed class Strip : NativeWindow
    {
        private int colorRef;

        internal void Show(Rectangle bounds, Color color, byte alpha)
        {
            if (Handle == 0)
            {
                CreateHandle(new CreateParams
                {
                    Caption = "MouseBorder Overlay",
                    Style = unchecked((int)0x80000000), // WS_POPUP
                    ExStyle = 0x080800A0, // NOACTIVATE | LAYERED | TOOLWINDOW | TRANSPARENT
                });
            }

            colorRef = ColorTranslator.ToWin32(color);
            if (!Native.SetLayeredWindowAttributes(Handle, 0, alpha, 2)
                || !Native.SetWindowPos(Handle, -1, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x0050))
                throw new Win32Exception();

            Native.InvalidateRect(Handle, 0, false);
        }

        internal void Hide()
        {
            if (Handle != 0)
                Native.ShowWindow(Handle, 0);
        }

        protected override void WndProc(ref Message message)
        {
            switch (message.Msg)
            {
                case 0x0084: // WM_NCHITTEST
                    message.Result = -1; // HTTRANSPARENT
                    return;
                case 0x0021: // WM_MOUSEACTIVATE
                    message.Result = 3; // MA_NOACTIVATE
                    return;
                case 0x0014: // WM_ERASEBKGND
                    message.Result = 1;
                    return;
                case 0x000F: // WM_PAINT
                    nint dc = Native.BeginPaint(Handle, out var paint);
                    nint brush = Native.CreateSolidBrush(colorRef);
                    try
                    {
                        if (dc != 0 && brush != 0)
                            Native.FillRect(dc, in paint.Bounds, brush);
                    }
                    finally
                    {
                        if (brush != 0)
                            Native.DeleteObject(brush);
                        Native.EndPaint(Handle, in paint);
                    }
                    message.Result = 0;
                    return;
                default:
                    base.WndProc(ref message);
                    return;
            }
        }
    }
}
