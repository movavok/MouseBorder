using System.Drawing;
using MouseBorder;

var screen = new Rectangle(0, 0, 1920, 1080);
var state = new HandoffState();
state.Reset(new Point(600, 400), screen, screen);

Check(Handoff.None, state.Observe(new(1, 500), false), "physical edge");
Check(Handoff.None, state.Observe(new(510, 650), true), "unrelated injected interior");
Check(Handoff.Arrival, state.Observe(new(1, 544), true), "initial edge entry");
Check(Handoff.None, state.Observe(new(30, 543), true), "continued remote movement");
Check(Handoff.Departure, state.Observe(new(960, 4), false), "park at top");
Check(Handoff.None, state.Depart(), "duplicate helper show");
Check(Handoff.Arrival, state.Observe(new(962, 5), true), "relative entry after park");
Check(Handoff.None, state.Arrive(), "duplicate helper hide");
Check(Handoff.Departure, state.Depart(), "rapid helper departure");
Check(Handoff.Arrival, state.Arrive(), "rapid helper return");
Check(Handoff.None, state.Observe(new(960, 4), false), "ordinary movement through park");
Check(Handoff.None, state.Observe(new(750, 650), false, accepted: false), "suppressed move");
Check(Handoff.None, state.Observe(new(961, 4), false), "suppressed move did not replace last location");

state.Reset(new(10, 200), screen, new Rectangle(-1280, 0, 3200, 1080));
Check(Handoff.Arrival, state.Observe(new(-1278, 205), true), "entry on monitor with negative coordinates");
Check(Handoff.Departure, state.Observe(new(960, 540), false), "park at center");
state.Reset(new(600, 400), screen, screen);
Check(Handoff.None, state.Observe(new(601, 401), true), "reset clears away state");
Console.WriteLine("Handoff tests passed.");

static void Check(Handoff expected, Handoff actual, string scenario)
{
    if (actual != expected)
        throw new InvalidOperationException($"{scenario}: expected {expected}, got {actual}.");
}
