using System.Drawing;

namespace MouseBorder;

internal enum Handoff { None, Arrival, Departure }

internal sealed class HandoffState
{
    private const int ParkJump = 24;
    private const int EdgeMargin = 8; // MWB targets two pixels in, before coordinate conversion.
    private Point position;
    private Rectangle primary;
    private Rectangle desktop;
    private Handoff last;

    internal void Reset(Point cursor, Rectangle primaryBounds, Rectangle desktopBounds)
    {
        position = cursor;
        primary = primaryBounds;
        desktop = desktopBounds;
        last = Handoff.None;
    }

    internal Handoff Observe(Point next, bool injected, bool accepted = true)
    {
        if (next == position)
            return Handoff.None;

        int distance = Math.Max(Math.Abs(next.X - position.X), Math.Abs(next.Y - position.Y));
        var center = new Point(primary.Left + primary.Width / 2, primary.Top + primary.Height / 2);

        // SetCursorPos is delivered to the low-level hook without the SendInput flag.
        bool parked = next == center || next == new Point(center.X, 4);
        if (!injected && parked && distance >= ParkJump)
        {
            position = next;
            return Depart();
        }

        if (!accepted)
            return Handoff.None;

        position = next;
        if (!injected || last == Handoff.Arrival)
            return Handoff.None;

        // After a departure MWB can deliver relative input. Cold starts need the stronger
        // edge/center signature rather than treating any injected mouse move as arrival.
        bool atEdge = next.X < desktop.Left + EdgeMargin || next.X >= desktop.Right - EdgeMargin
            || next.Y < desktop.Top + EdgeMargin || next.Y >= desktop.Bottom - EdgeMargin;
        bool nearCenter = Math.Abs(next.X - center.X) <= 2 && Math.Abs(next.Y - center.Y) <= 2;
        if (last != Handoff.Departure && !(distance >= ParkJump && (atEdge || nearCenter)))
            return Handoff.None;

        return Arrive();
    }

    internal Handoff Arrive() => Change(Handoff.Arrival);

    internal Handoff Depart() => Change(Handoff.Departure);

    private Handoff Change(Handoff next)
    {
        if (last == next)
            return Handoff.None;

        last = next;
        return last;
    }
}
