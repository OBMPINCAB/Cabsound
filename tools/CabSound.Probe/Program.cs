using CabSound.Core;
using CabSound.Platform;
using MenuItem = CabSound.Core.MenuItem;
using Binding = CabSound.Core.Binding;

// CabSound Probe: checks everything step 3 touches. Changes nothing, except the menu test
// sends VPX its pause key (P) so the table pauses while the test menu is open.
// "tone ..." runs the bass routing test tone instead (see ToneTest.cs).
if (args is ["tone", ..] or ["clicks", ..] or ["voice", ..]) return ToneTest.Run(args);
if (args is ["device"])
{
    var d = AudioDevice.Find(null, "USB Sound Device");
    Console.WriteLine(d is null ? "USB Sound Device: NOT FOUND" : $"Found: {d.FriendlyName}\nID: {d.ID}");
    return d is null ? 1 : 0;
}
if (args is ["eqapo"])
{
    var d = AudioDevice.Find(null, "USB Sound Device");
    Console.WriteLine(d is null ? "USB Sound Device: NOT FOUND" : $"Equalizer APO on {d.FriendlyName}: {EqApoCheck.Status(d.ID)}");
    return 0;
}

var logPath = Path.Combine(Environment.CurrentDirectory, "probe-log.txt");
var log = new StreamWriter(logPath, append: false) { AutoFlush = true };
void Say(string s) { var line = $"{DateTime.Now:HH:mm:ss.fff}  {s}"; Console.WriteLine(line); log.WriteLine(line); }

Say("CabSound Probe - changes nothing. Close this window to stop.");

Try("Sound", () => Say($"Sound device: {SystemVolume.DeviceName()}, Windows volume {SystemVolume.Get()}%"));

Try("Joysticks", () =>
{
    var joys = JoystickReader.List();
    if (joys.Count == 0) Say("Joysticks: none found");
    foreach (var (id, name) in joys) Say($"Joystick {id}: {name}");
});

var reserved = new List<ReservedInput>();
MenuKeys? menuKeys = null;
Try("VPX keys", () =>
{
    var ini = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VPinballX", "VPinballX.ini");
    var vpx = ConflictChecker.FromVpxIni(File.ReadAllText(ini));
    reserved.AddRange(vpx);
    menuKeys = MenuKeys.FromVpx(vpx);
    Say($"VPX: {vpx.Count} keys/buttons in use; menu keys {(menuKeys is null ? "NOT FOUND" : "found")}");
});
Try("Popper keys", () =>
{
    var pop = ConflictChecker.FromPopper(PopperControls.Read());
    reserved.AddRange(pop);
    Say($"Popper: {pop.Count} keys/buttons in use");
});

var twins = new ButtonTwins();
var started = Environment.TickCount64;

string Clash(InputId input)
{
    twins.Learn(input, Environment.TickCount64 - started);
    var all = twins.Expand(input);
    var hits = reserved.Where(r => all.Contains(r.Input)).Select(r => $"{r.Owner} {r.Name}").ToList();
    return hits.Count == 0 ? "FREE (safe to use)" : "IN USE by " + string.Join(", ", hits);
}

string KeyName(int vk) => Enum.IsDefined(typeof(ConsoleKey), vk) ? ((ConsoleKey)vk).ToString() : vk switch
{
    0xA0 => "LeftShift", 0xA1 => "RightShift", 0xA2 => "LeftCtrl", 0xA3 => "RightCtrl",
    0xA4 => "LeftAlt", 0xA5 => "RightAlt", _ => "?"
};

var keyboard = new KeyboardWatcher();

// ---- Menu test: hold Volume Up 1 s to open, flippers move, magna saves change, Start saves ----
var overlay = new TestOverlay();
var gestures = new GestureDetector(ControlLayouts.PinVolStyle(), 2000);
var menuLock = new object();
OverlayMenu? menu = null;
var paused = false;
var lastTable = "";
var testLevel = new TableLevel("Test", 50, 50, 0, 0, 0);

string MenuText(OverlayMenu m)
{
    string Row(MenuItem item, string value) => $"{(m.Selected == item ? "\u25B6 " : "    ")}{item,-10} {value}";
    var l = m.Level;
    return "CabSound MENU TEST\n(flippers should NOT move)\n\n" + string.Join("\n",
        Row(MenuItem.Table, $"{l.Volume}"), Row(MenuItem.Backglass, $"{l.BackglassDb} dB"),
        Row(MenuItem.Front, $"{l.FrontDb} dB"), Row(MenuItem.Rear, $"{l.RearDb} dB"),
        Row(MenuItem.Sub, $"{l.SubDb} dB"), Row(MenuItem.NightMode, m.NightMode ? "On" : "Off")) +
        "\n\nStart = save   Hold Vol Up = cancel";
}

void OpenOrCancelMenu(long now)
{
    lock (menuLock)
    {
        if (menu is not null) { menu.Handle(MenuCommand.Cancel, now); return; }
        if (menuKeys is null) { Say("MENU   can't open: VPX menu keys not found"); return; }
        menu = new OverlayMenu(testLevel, false, 10, now);
        keyboard.HoldBack = vk => menuKeys.ShouldHoldBack(vk);
        if (lastTable.StartsWith("VP.")) { KeySender.Tap(menuKeys.Pause); paused = true; }
        overlay.Show(MenuText(menu));
        Say($"MENU   opened (table paused: {paused}). Try flippers, magna saves, then Start.");
    }
}

void CloseMenuIfDone()
{
    lock (menuLock)
    {
        if (menu is null || menu.State == MenuState.Open) return;
        keyboard.HoldBack = null;
        if (paused) { KeySender.Tap(menuKeys!.Pause); paused = false; }
        overlay.Hide();
        Say($"MENU   closed: {menu.State}. Did the flippers/magna/start stay still in VPX? Did you see the box?");
        menu = null;
    }
}

var joystick = new JoystickReader();
joystick.Button += (id, button, down) =>
{
    var now = Environment.TickCount64;
    var actions = down ? gestures.Down(InputId.Joy(button), now) : gestures.Up(InputId.Joy(button), now);
    if (actions.Contains(CabAction.OpenMenu)) OpenOrCancelMenu(now);
    if (down) Say($"PRESS  joystick {id} button {button,2}  -> {Clash(InputId.Joy(button))}");
};

keyboard.Key += (vk, down) =>
{
    lock (menuLock)
    {
        if (menu is not null && menuKeys?.ToCommand(vk) is MenuCommand cmd)
        {
            if (down)
            {
                menu.Handle(cmd, Environment.TickCount64);
                overlay.Show(MenuText(menu));
                Say($"MENU   {cmd} (key 0x{vk:X2} held back from VPX)");
            }
            return;
        }
    }
    if (down) Say($"PRESS  key 0x{vk:X2} {KeyName(vk),-12} -> {Clash(InputId.Key(vk))}");
};
keyboard.Start();

Say("Watching. Press cabinet buttons, launch a table, then HOLD Volume Up 1 second for the menu test.");

var nextTableCheck = DateTime.MinValue;
while (true)
{
    joystick.Poll();
    var tickNow = Environment.TickCount64;
    if (gestures.Tick(tickNow).Contains(CabAction.OpenMenu)) OpenOrCancelMenu(tickNow);
    lock (menuLock) menu?.Tick(tickNow);
    CloseMenuIfDone();
    if (DateTime.Now >= nextTableCheck)
    {
        nextTableCheck = DateTime.Now.AddSeconds(2);
        Try("Table", () =>
        {
            var key = TableWatcher.CurrentKey();
            if (key != lastTable) { Say($"TABLE  now: {key}"); lastTable = key; }
        });
    }
    Thread.Sleep(20);
}

void Try(string what, Action action)
{
    try { action(); }
    catch (Exception e) { Say($"ERROR ({what}): {e.Message}"); }
}
