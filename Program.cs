using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;

namespace Knobly;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(true, "Local\\F75KnobStudio06", out bool first);
        if (!first) { MessageBox.Show("Knobly or F75 Knob Studio v0.6 is already running. Exit it from the system tray first."); return; }
        ApplicationConfiguration.Initialize();
        Application.Run(new StudioWindow(args.Contains("--startup", StringComparer.OrdinalIgnoreCase)));
    }
}
internal sealed class StudioSettings
{
    public string Clockwise { get; set; } = "Page Down";
    public string Counterclockwise { get; set; } = "Page Up";
    public string Press { get; set; } = "Play/Pause";
    public string ClockwiseShortcut { get; set; } = "Ctrl+Tab";
    public string CounterclockwiseShortcut { get; set; } = "Ctrl+Shift+Tab";
    public string PressShortcut { get; set; } = "Ctrl+Space";
    public List<MacroStep> PressMacro { get; set; } = new();
    public string Theme { get; set; } = "Coffee";
    public string Appearance { get; set; } = "System";
    public bool ResumeOnStartup { get; set; }
}
internal sealed class StudioWindow : Form
{
    private Palette _palette = Palette.Create("Coffee", false);
    private static readonly string[] Options = { "Original action", "Do nothing", "Page Down", "Page Up", "Scroll Down", "Scroll Up", "Play/Pause", "Next Track", "Previous Track", "Volume Up", "Volume Down", "Mute", "Ctrl+Tab", "Ctrl+Shift+Tab", "Zoom In (Ctrl++)", "Zoom Out (Ctrl+-)", "Zoom Reset (Ctrl+0)", "Up Arrow", "Down Arrow", "Left Arrow", "Right Arrow", "Custom shortcut" };
    private readonly ActionPicker _cw = new(), _ccw = new(), _press = new();
    private readonly ToolTip _tips = new();
    private readonly Icon _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? (Icon)SystemIcons.Application.Clone();
    private readonly ThemeToggle _enabled = new() { AccessibleName = "Enable remapping", TabIndex = 2 };
    private readonly KnobMark _mark = new();
    private readonly SurfaceButton _theme = new() { Kind = "theme", AccessibleName = "Cycle color theme" }, _appearance = new() { Kind = "appearance", AccessibleName = "Toggle light or dark appearance" };
    private readonly StartupCheck _startup = new() { Text = "Start with Windows", AccessibleName = "Start with Windows" };
    private readonly bool _launchedAtStartup;
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "Knobly";
    private readonly Label _status = new() { AutoSize = true }, _last = new() { AutoSize = false }, _notice = new() { AutoSize = false };
    private readonly Label _remapDetail = new() { AutoSize = true };
    private readonly StatusDot _dot = new();
    private readonly List<Label> _mutedLabels = new();
    private readonly List<ThemeCard> _cards = new();
    private readonly List<SurfaceButton> _buttons = new();
    private Icon? _dynamicTrayIcon;
    private bool _uiReady;
    private string? _hookError;
    private readonly NotifyIcon _tray;
    private readonly ToolStripMenuItem _toggle;
    private readonly string _file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Knobly", "settings-v09.json");
    private readonly string _v083File = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Knobly", "settings-v083.json");
    private readonly string _v082File = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Knobly", "settings-v082.json");
    private readonly string _v081File = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Knobly", "settings-v081.json");
    private readonly string _v08File = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Knobly", "settings-v08.json");
    private readonly string _previousFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Knobly", "settings-v07.json");
    private readonly string _legacyFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "F75KnobStudio", "settings-v06.json");
    private StudioSettings _settings = new();
    private Native.LowLevelKeyboardProc? _callback;
    private IntPtr _hook;
    private readonly HashSet<uint> _suppressed = new();
    private bool _exit;
    private int _generation;
    private CancellationTokenSource? _macroRun;
    private string _lastEvent = "No knob input yet";

    public StudioWindow(bool launchedAtStartup)
    {
        _launchedAtStartup = launchedAtStartup;
        Text = "Knobly"; StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96); ClientSize = new Size(720, 552);
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        Font = new Font("Segoe UI", 10f); Icon = _appIcon;
        LoadSettings();
        var header = new Panel { Location = new Point(18, 20), Size = new Size(684, 70) }; Controls.Add(header);
        _mark.SetBounds(0, 0, 64, 64); header.Controls.Add(_mark);
        header.Controls.Add(new Label { Text = "Knobly", Font = new Font("Segoe UI Semibold", 23f), AutoSize = true, Location = new Point(78, 4) });
        AddMuted(header, "A little twist of customization.", 80, 43);
        _theme.SetBounds(518, 17, 120, 36); header.Controls.Add(_theme);
        _appearance.SetBounds(648, 17, 36, 36); header.Controls.Add(_appearance);
        _theme.Click += (_, _) => { string[] names = { "Coffee", "Slate", "Lavender", "Graphite" }; _settings.Theme = names[(Array.IndexOf(names, _settings.Theme) + 1) % names.Length]; ChangeAppearance(); };
        _appearance.Click += (_, _) => { _settings.Appearance = IsDark() ? "Light" : "Dark"; ChangeAppearance(); };
        _appearance.ContextMenuStrip = new ContextMenuStrip();
        foreach (string mode in new[] { "System", "Light", "Dark" }) { string choice = mode; _appearance.ContextMenuStrip.Items.Add(choice, null, (_, _) => { _settings.Appearance = choice; ChangeAppearance(); }); }
        _tips.SetToolTip(_theme, "Click to cycle Coffee, Slate, Lavender and Graphite");
        var remap = Card(18, 100, 684, 70);
        remap.Controls.Add(new Label { Text = "Remapping", AutoSize = true, Font = new Font("Segoe UI Semibold", 11f), Location = new Point(14, 13) });
        _remapDetail.Location = new Point(15, 38); _remapDetail.Font = new Font("Segoe UI", 9f); _mutedLabels.Add(_remapDetail); remap.Controls.Add(_remapDetail);
        _enabled.SetBounds(604, 20, 65, 29); _enabled.Enabled = false; remap.Controls.Add(_enabled);
        var controls = Card(18, 182, 684, 242); controls.ShowRowDividers = true;
        AddMuted(controls, "KNOB CONTROLS", 14, 13);
        AddRow(controls, 40, "Clockwise", "Turn right", "cw", _cw, _settings.Clockwise, () => _settings.ClockwiseShortcut, v => _settings.ClockwiseShortcut = v);
        AddRow(controls, 106, "Counterclockwise", "Turn left", "ccw", _ccw, _settings.Counterclockwise, () => _settings.CounterclockwiseShortcut, v => _settings.CounterclockwiseShortcut = v);
        AddRow(controls, 172, "Press", "Push the knob", "press", _press, _settings.Press, () => _settings.PressShortcut, v => _settings.PressShortcut = v);
        _startup.SetBounds(18, 436, 235, 32); _startup.Checked = HasStartup(); Controls.Add(_startup);
        _tips.SetToolTip(_startup, "Start Knobly hidden at sign-in and restore its last remapping state. Keep this folder in place.");
        _startup.CheckedChanged += (_, _) => SetStartup();
        var separator = new ThemeLine(); separator.SetBounds(18, 480, 684, 1); Controls.Add(separator);
        _dot.SetBounds(18, 498, 11, 16); Controls.Add(_dot);
        _status.Location = new Point(34, 495); _status.Font = new Font("Segoe UI Semibold", 10f); Controls.Add(_status);
        _last.SetBounds(18, 521, 320, 20); _last.Font = new Font("Segoe UI", 8f); _last.AutoEllipsis = true; _last.Text = _lastEvent; _mutedLabels.Add(_last); Controls.Add(_last);
        _notice.SetBounds(445, 521, 257, 20); _notice.Font = new Font("Segoe UI", 8f); _notice.TextAlign = ContentAlignment.MiddleRight; _notice.AutoEllipsis = true; _mutedLabels.Add(_notice); Controls.Add(_notice);
        _notice.Text = "Global media keys  ·  v0.9.1";
        var reset = MakeButton("Reset controls", 112); reset.Kind = "link"; reset.SetBounds(285, 490, 120, 30); Controls.Add(reset);
        reset.Click += (_, _) => { _enabled.Checked = false; _cw.SelectedItem = Options[0]; _ccw.SelectedItem = Options[0]; _press.SelectedItem = Options[0]; };
        var hide = MakeButton("Hide to tray", 108); hide.SetBounds(594, 490, 108, 30); Controls.Add(hide); hide.Click += (_, _) => Hide();
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open settings", null, (_, _) => ShowWindow());
        _toggle = new ToolStripMenuItem("Enable remapping") { Enabled = false }; _toggle.Click += (_, _) => { if (_hook != IntPtr.Zero) _enabled.Checked = !_enabled.Checked; }; menu.Items.Add(_toggle);
        menu.Items.Add("Emergency OFF", null, (_, _) => _enabled.Checked = false);
        menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("Exit", null, (_, _) => ExitApp());
        _tray = new NotifyIcon { Icon = _appIcon, Text = "Knobly — OFF", Visible = true, ContextMenuStrip = menu };
        _tray.DoubleClick += (_, _) => ShowWindow();
        _enabled.CheckedChanged += (_, _) => { InvalidateActions(); UpdateStatus(); _settings.ResumeOnStartup = _enabled.Checked; SaveSettings(); };
        foreach (var combo in new[] { _cw, _ccw, _press }) combo.SelectedIndexChanged += (_, _) => { InvalidateActions(); SaveSettings(); };
        Shown += (_, _) => { InstallHook(); if (_launchedAtStartup && _hook != IntPtr.Zero) { _enabled.Checked = _settings.ResumeOnStartup; Hide(); } };
        FormClosing += (_, e) => { if (!_exit && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };
        FormClosed += (_, _) => Cleanup();
        VisibleChanged += (_, _) => { if (Visible && _uiReady) { _last.Text = _lastEvent; RefreshSystemTheme(); } };
        _uiReady = true; ApplyTheme(); SaveSettings();
    }
    private ThemeCard Card(int x, int y, int w, int h)
    {
        var card = new ThemeCard(); card.SetBounds(x, y, w, h); _cards.Add(card); Controls.Add(card); return card;
    }
    private void AddMuted(Control parent, string text, int x, int y)
    {
        var l = new Label { Text = text, AutoSize = true, Font = new Font("Segoe UI", 9f), Location = new Point(x, y) }; _mutedLabels.Add(l); parent.Controls.Add(l);
    }
    private SurfaceButton MakeButton(string text, int width)
    {
        var b = new SurfaceButton { Text = text, Width = width, Height = 30, Font = new Font("Segoe UI", 9f) }; _buttons.Add(b); return b;
    }
    private void AddRow(ThemeCard parent, int y, string label, string sub, string glyph, ActionPicker combo, string value, Func<string> getShortcut, Action<string> setShortcut)
    {
        var tile = new DirectionMark(glyph); tile.SetBounds(14, y+5, 38, 38); parent.Controls.Add(tile);
        parent.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(60, y+3), Font = new Font("Segoe UI Semibold", 10f) });
        AddMuted(parent, sub, 60, y+25);
        combo.Items.AddRange(Options); if (glyph == "press") combo.Items.Add("Custom macro"); combo.AccessibleName = label + " action"; combo.SetBounds(386, y+8, 283, 30);
        combo.SelectedItem = combo.Items.Contains(value) ? value : Options[0]; parent.Controls.Add(combo);
        var edit = MakeButton("Edit…", 64); edit.SetBounds(605, y+8, 64, 30); parent.Controls.Add(edit);
        void Refresh() {
            bool macro = Equals(combo.SelectedItem, "Custom macro"); bool custom = macro || Equals(combo.SelectedItem, "Custom shortcut"); edit.Visible = custom; combo.Width = custom ? edit.Left - combo.Left - Math.Max(4, (int)(8 * DeviceDpi / 96f)) : edit.Right - combo.Left;
            _tips.SetToolTip(edit, macro ? "Edit press macro" : "Shortcut: " + getShortcut()); _tips.SetToolTip(combo, macro ? $"Macro: {_settings.PressMacro.Count} steps" : custom ? getShortcut() : "Choose an action");
        }
        void Edit()
        {
            _enabled.Checked = false;
            if (Equals(combo.SelectedItem, "Custom macro"))
            {
                using var dialog = new MacroDialog(_settings.PressMacro, _palette);
                if (dialog.ShowDialog(this) == DialogResult.OK) { _settings.PressMacro = dialog.Steps; InvalidateActions(); SaveSettings(); Refresh(); }
                else if (!MacroRules.Valid(_settings.PressMacro, out _)) combo.SelectedItem = Options[0];
            }
            else
            {
                using var dialog = new ShortcutDialog(getShortcut(), _palette);
                if (dialog.ShowDialog(this) == DialogResult.OK) { setShortcut(dialog.Shortcut); InvalidateActions(); SaveSettings(); Refresh(); }
            }
        }
        combo.SelectedIndexChanged += (_, _) => { Refresh(); if (_uiReady && Equals(combo.SelectedItem, "Custom macro") && !MacroRules.Valid(_settings.PressMacro, out _)) { _enabled.Checked = false; BeginInvoke(new Action(() => { if (!_exit && Equals(combo.SelectedItem, "Custom macro")) Edit(); })); } };
        edit.Click += (_, _) => Edit();
        // Visible reflects parent visibility before the form is shown, so refresh again on first display.
        parent.VisibleChanged += (_, _) => { if (parent.Visible) Refresh(); };
        Refresh();
    }
    private bool IsDark() => _settings.Appearance == "Dark" || (_settings.Appearance == "System" && Palette.SystemDark());
    private void ChangeAppearance()
    {
        if (!_uiReady) return;
        ApplyTheme(); SaveSettings();
    }
    private void RefreshSystemTheme()
    {
        if (_uiReady && _settings.Appearance == "System" && _palette.Dark != IsDark()) ApplyTheme();
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg is 0x001A or 0x031A) RefreshSystemTheme();
    }
    private void ApplyTheme()
    {
        _palette = Palette.Create(_settings.Theme, IsDark());
        SuspendLayout();
        void PaintTree(Control c, Color surface)
        {
            if (c is ThemeCard card) { card.Palette = _palette; surface = _palette.Panel; card.BackColor = _palette.Bg; }
            else if (c is ActionPicker picker) { picker.Palette = _palette; c.BackColor = surface; }
            else if (c is SurfaceButton button) { button.Palette = _palette; c.BackColor = surface; }
            else if (c is StartupCheck startup) { startup.Palette = _palette; c.BackColor = surface; }
            else if (c is ThemeLine line) { line.LineColor = _palette.Border; c.BackColor = surface; }
            else if (c is DirectionMark direction) { direction.Palette = _palette; c.BackColor = surface; }
            else c.BackColor = surface;
            c.ForeColor = _palette.Ink;
            foreach (Control child in c.Controls) PaintTree(child, surface);
            c.Invalidate();
        }
        PaintTree(this, _palette.Bg);
        foreach (var label in _mutedLabels) label.ForeColor = _palette.Muted;
        _theme.Text = _settings.Theme;
        _appearance.Dark = _palette.Dark;
        _tips.SetToolTip(_appearance, $"{_settings.Appearance} appearance — click to toggle light/dark; right-click for System, Light or Dark");
        if (_appearance.ContextMenuStrip is { } appearanceMenu) StyleMenu(appearanceMenu);
        ApplyTitleBar();
        _enabled.Palette = _palette; _mark.Palette = _palette;
        if (_tray.ContextMenuStrip is { } menu) { menu.BackColor = _palette.Panel; menu.ForeColor = _palette.Ink; menu.Renderer = new ToolStripProfessionalRenderer(new TrayColors(_palette)); foreach (ToolStripItem item in menu.Items) { item.BackColor = _palette.Panel; item.ForeColor = _palette.Ink; } }
        UpdateStatus(); ResumeLayout(true);
    }
    private void LoadSettings()
    {
        try {
            string source = File.Exists(_file) ? _file : File.Exists(_v083File) ? _v083File : File.Exists(_v082File) ? _v082File : File.Exists(_v081File) ? _v081File : File.Exists(_v08File) ? _v08File : File.Exists(_previousFile) ? _previousFile : _legacyFile;
            if (File.Exists(source)) _settings = JsonSerializer.Deserialize<StudioSettings>(File.ReadAllText(source)) ?? new();
            if (!new[] { "Coffee", "Slate", "Lavender", "Graphite" }.Contains(_settings.Theme)) _settings.Theme = "Coffee";
            if (!new[] { "System", "Light", "Dark" }.Contains(_settings.Appearance)) _settings.Appearance = "System";
            if (!Shortcuts.TryParse(_settings.ClockwiseShortcut, out _)) _settings.ClockwiseShortcut = "Ctrl+Tab";
            if (!Shortcuts.TryParse(_settings.CounterclockwiseShortcut, out _)) _settings.CounterclockwiseShortcut = "Ctrl+Shift+Tab";
            if (!Shortcuts.TryParse(_settings.PressShortcut, out _)) _settings.PressShortcut = "Ctrl+Space";
            if (!MacroRules.Valid(_settings.PressMacro, out _)) { _settings.PressMacro = new(); if (_settings.Press == "Custom macro") _settings.Press = Options[0]; }
        }
        catch { _notice.Text = "Saved settings could not be loaded; using defaults."; }
    }
    private void SaveSettings()
    {
        _settings.Clockwise = _cw.SelectedItem?.ToString() ?? Options[0]; _settings.Counterclockwise = _ccw.SelectedItem?.ToString() ?? Options[0]; _settings.Press = _press.SelectedItem?.ToString() ?? Options[0];
        try { Directory.CreateDirectory(Path.GetDirectoryName(_file)!); File.WriteAllText(_file, JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true })); _notice.Text = "Global media keys  ·  v0.9.1"; }
        catch (Exception e) { _notice.Text = "Settings save failed: " + e.Message; }
    }
    private bool _changingStartup;
    private string StartupCommand => "\"" + Application.ExecutablePath + "\" --startup";
    private bool HasStartup()
    {
        try { using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey); return string.Equals(key?.GetValue(RunName) as string, StartupCommand, StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }
    private void SetStartup()
    {
        if (_changingStartup) return;
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey);
            if (key is null) throw new InvalidOperationException("Windows startup settings unavailable.");
            if (_startup.Checked) { key.SetValue(RunName, StartupCommand, Microsoft.Win32.RegistryValueKind.String); _settings.ResumeOnStartup = _enabled.Checked; SaveSettings(); }
            else { key.DeleteValue(RunName, false); }
        }
        catch (Exception e)
        {
            _changingStartup = true; _startup.Checked = HasStartup(); _changingStartup = false;
            MessageBox.Show(this, "Could not update Windows startup: " + e.Message, "Knobly", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
    private void StyleMenu(ContextMenuStrip menu)
    {
        menu.BackColor = _palette.Panel; menu.ForeColor = _palette.Ink;
        menu.Renderer = new ToolStripProfessionalRenderer(new TrayColors(_palette));
        foreach (ToolStripItem item in menu.Items) { item.BackColor = _palette.Panel; item.ForeColor = _palette.Ink; }
    }
    private void ApplyTitleBar()
    {
        if (!IsHandleCreated) return;
        int dark = _palette.Dark ? 1 : 0, bg = ColorTranslator.ToWin32(_palette.Bg), ink = ColorTranslator.ToWin32(_palette.Ink), corner = 2;
        DwmSetWindowAttribute(Handle, 20, ref dark, 4);
        DwmSetWindowAttribute(Handle, 35, ref bg, 4);
        DwmSetWindowAttribute(Handle, 36, ref ink, 4);
        DwmSetWindowAttribute(Handle, 34, ref bg, 4);
        DwmSetWindowAttribute(Handle, 33, ref corner, 4);
    }
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); ApplyTitleBar(); }
    private void InstallHook()
    {
        if (_hook != IntPtr.Zero) return;
        _callback = OnKeyboard;
        _hook = Native.SetWindowsHookEx(13, _callback, Native.GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero) { _hookError = $"Listener failed ({Marshal.GetLastWin32Error()})"; UpdateStatus(); return; }
        _enabled.Enabled = true; _toggle.Enabled = true; UpdateStatus();
    }
    private void UpdateStatus()
    {
        bool active = _enabled.Checked && _hook != IntPtr.Zero;
        _enabled.Invalidate(); _mark.Active = active; _mark.Invalidate();
        _dot.DotColor = active ? _palette.Green : _palette.Muted; _dot.Invalidate();
        _remapDetail.Text = active ? "Your custom controls are active" : "Original keyboard controls active";
        _status.Text = _hook == IntPtr.Zero ? _hookError ?? "Starting listener…" : active ? "Active" : "Disabled";
        _status.ForeColor = active ? _palette.Green : _palette.Muted;
        _tray.Text = active ? "Knobly — ON" : "Knobly — OFF";
        _toggle.Text = active ? "Pause remapping" : "Enable remapping";
        var next = KnobMark.CreateIcon(_palette, active);
        if (next != null) { _tray.Icon = next; _dynamicTrayIcon?.Dispose(); _dynamicTrayIcon = next; }
    }
    private IntPtr OnKeyboard(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var k = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
            // Do NOT reject all injected events: the F75's media keys are injected.
            // Reject only inputs marked with our own SendInput token.
            if (k.dwExtraInfo != Native.OwnTag && (k.vkCode is 0xAF or 0xAE or 0xAD))
            {
                bool down = wParam == (IntPtr)0x100 || wParam == (IntPtr)0x104;
                bool up = wParam == (IntPtr)0x101 || wParam == (IntPtr)0x105;
                if (up && _suppressed.Remove(k.vkCode)) return (IntPtr)1;
                if (down)
                {
                    string name = k.vkCode == 0xAF ? "Clockwise" : k.vkCode == 0xAE ? "Counterclockwise" : "Press";
                    string action = k.vkCode == 0xAF ? _settings.Clockwise : k.vkCode == 0xAE ? _settings.Counterclockwise : _settings.Press;
                    string shortcut = k.vkCode == 0xAF ? _settings.ClockwiseShortcut : k.vkCode == 0xAE ? _settings.CounterclockwiseShortcut : _settings.PressShortcut;
                    bool original = action == Options[0] || (k.vkCode == 0xAF && action == "Volume Up") || (k.vkCode == 0xAE && action == "Volume Down") || (k.vkCode == 0xAD && action == "Mute");
                    bool alreadySuppressed = _suppressed.Contains(k.vkCode);
                    bool consume = alreadySuppressed || (_enabled.Checked && !original);
                    _lastEvent = $"{name} → {(consume ? action : "original")}  |  flags 0x{k.flags:X2}";
                    if (consume) _suppressed.Add(k.vkCode);
                    int generation = _generation;
                    // Post output outside the hook callback to avoid re-entrancy and slow hooks.
                    if (Visible || (consume && _enabled.Checked && !original && action != Options[1]))
                        BeginInvoke(new Action(() => {
                            if (_exit || IsDisposed) return;
                            if (Visible) _last.Text = _lastEvent;
                            if (consume && _enabled.Checked && generation == _generation && !original && action != Options[1])
                            {
                                if (action == "Custom macro") { if (!alreadySuppressed) StartMacro(generation); }
                                else if (!PerformAction(action, shortcut, out int error)) { _enabled.Checked = false; _status.Text = $"Output failed ({error}); remapping paused"; }
                            }
                        }));
                    if (consume) return (IntPtr)1;
                }
            }
        }
        return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
    }
    private void InvalidateActions()
    {
        _generation++;
        _macroRun?.Cancel();
    }
    private async void StartMacro(int generation)
    {
        if (_macroRun != null || !_enabled.Checked || _exit || generation != _generation) return;
        if (!MacroRules.Valid(_settings.PressMacro, out _)) { _enabled.Checked = false; return; }
        var steps = _settings.PressMacro.Select(step => new MacroStep { Kind = step.Kind, Value = step.Value }).ToArray();
        using var run = new CancellationTokenSource();
        _macroRun = run;
        try
        {
            foreach (var step in steps)
            {
                run.Token.ThrowIfCancellationRequested();
                if (_exit || !_enabled.Checked || generation != _generation) break;
                if (step.Kind == "Delay") { await Task.Delay(int.Parse(step.Value, System.Globalization.CultureInfo.InvariantCulture), run.Token); continue; }
                Native.INPUT[] inputs;
                if (step.Kind == "Text") inputs = step.Value.SelectMany(ch => new[] { Native.Unicode(ch, false), Native.Unicode(ch, true) }).ToArray();
                else { if (!Shortcuts.TryParse(step.Value, out ushort[] keys)) throw new InvalidOperationException("Invalid macro shortcut"); inputs = Keys(keys); }
                if (!Send(inputs, out int error)) throw new InvalidOperationException($"Output failed ({error})");
                // Yield between steps, even without an explicit delay, so OFF can be processed.
                await Task.Delay(15, run.Token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!_exit && !IsDisposed) { _enabled.Checked = false; _status.Text = "Macro stopped: " + ex.Message; } }
        finally { if (ReferenceEquals(_macroRun, run)) _macroRun = null; }
    }
    private static bool PerformAction(string action, string shortcut, out int error)
    {
        if (action == "Custom shortcut")
        {
            if (!Shortcuts.TryParse(shortcut, out ushort[] keys)) { error = 87; return false; }
            return Send(Keys(keys), out error);
        }
        Native.INPUT[] inputs = action switch
        {
            "Scroll Down" => new[] { Native.Wheel(-120) }, "Scroll Up" => new[] { Native.Wheel(120) },
            "Page Down" => Keys(0x22), "Page Up" => Keys(0x21), "Play/Pause" => Keys(0xB3), "Next Track" => Keys(0xB0), "Previous Track" => Keys(0xB1),
            "Volume Up" => Keys(0xAF), "Volume Down" => Keys(0xAE), "Mute" => Keys(0xAD), "Ctrl+Tab" => Keys(0x11, 0x09), "Ctrl+Shift+Tab" => Keys(0x11, 0x10, 0x09),
            "Zoom In (Ctrl++)" => Keys(0x11, 0xBB), "Zoom Out (Ctrl+-)" => Keys(0x11, 0xBD), "Zoom Reset (Ctrl+0)" => Keys(0x11, 0x30),
            "Up Arrow" => Keys(0x26), "Down Arrow" => Keys(0x28), "Left Arrow" => Keys(0x25), "Right Arrow" => Keys(0x27), _ => Array.Empty<Native.INPUT>()
        };
        return Send(inputs, out error);
    }
    private static bool Send(Native.INPUT[] inputs, out int error)
    {
        if (inputs.Length == 0) { error = 0; return true; }
        uint sent = Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.INPUT>()); error = Marshal.GetLastWin32Error();
        return sent == inputs.Length;
    }
    private static Native.INPUT[] Keys(params ushort[] vks)
    {
        var inputs = new Native.INPUT[vks.Length * 2];
        for (int i = 0; i < vks.Length; i++) inputs[i] = Native.Key(vks[i], false);
        for (int i = 0; i < vks.Length; i++) inputs[vks.Length + i] = Native.Key(vks[vks.Length - i - 1], true);
        return inputs;
    }
    private void ShowWindow() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    private void ExitApp() { _exit = true; Close(); }
    private void Cleanup() { _exit = true; InvalidateActions(); if (_hook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_hook); _hook = IntPtr.Zero; } _tray.Visible = false; _tray.Dispose(); _tips.Dispose(); _dynamicTrayIcon?.Dispose(); _appIcon.Dispose(); }
}
internal static class Native
{
    internal static readonly UIntPtr OwnTag = new((uint)System.Security.Cryptography.RandomNumberGenerator.GetInt32(0x40000000, 0x7FFFFFFF));
    internal delegate IntPtr LowLevelKeyboardProc(int code, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] internal struct KBDLLHOOKSTRUCT { internal uint vkCode, scanCode, flags, time; internal UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] internal struct INPUT { internal uint type; internal INPUTUNION union; }
    [StructLayout(LayoutKind.Explicit)] internal struct INPUTUNION { [FieldOffset(0)] internal MOUSEINPUT mi; [FieldOffset(0)] internal KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] internal struct MOUSEINPUT { internal int dx, dy; internal uint mouseData, dwFlags, time; internal UIntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] internal struct KEYBDINPUT { internal ushort wVk, wScan; internal uint dwFlags, time; internal UIntPtr dwExtraInfo; }
    internal static INPUT Key(ushort vk, bool up) => new() { type = 1, union = new INPUTUNION { ki = new KEYBDINPUT { wVk = vk, dwFlags = (up ? 2u : 0u) | ((vk >= 0x21 && vk <= 0x28) || (vk >= 0xAD && vk <= 0xB3) || vk is 0x2D or 0x2E or 0x5B ? 1u : 0u), dwExtraInfo = OwnTag } } };
    internal static INPUT Unicode(char ch, bool up) => new() { type = 1, union = new INPUTUNION { ki = new KEYBDINPUT { wScan = (ushort)ch, dwFlags = 4u | (up ? 2u : 0u), dwExtraInfo = OwnTag } } };
    internal static INPUT Wheel(int delta) => new() { type = 0, union = new INPUTUNION { mi = new MOUSEINPUT { mouseData = unchecked((uint)delta), dwFlags = 0x0800, dwExtraInfo = OwnTag } } };
    [DllImport("user32.dll", SetLastError = true)] internal static extern IntPtr SetWindowsHookEx(int id, LowLevelKeyboardProc proc, IntPtr mod, uint threadId);
    [DllImport("user32.dll")] internal static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] internal static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] internal static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll", SetLastError = true)] internal static extern uint SendInput(uint count, INPUT[] inputs, int size);
}

internal static class Shortcuts
{
    // Deliberately limited to one key plus optional Ctrl/Alt/Shift/Win.
    private static readonly Dictionary<string, ushort> Modifiers = new(StringComparer.OrdinalIgnoreCase)
    { ["Ctrl"] = 0x11, ["Control"] = 0x11, ["Alt"] = 0x12, ["Shift"] = 0x10, ["Win"] = 0x5B };
    private static readonly Dictionary<string, ushort> Named = new(StringComparer.OrdinalIgnoreCase)
    { ["Space"] = 0x20, ["Tab"] = 9, ["Enter"] = 13, ["Escape"] = 27, ["Esc"] = 27, ["Backspace"] = 8,
      ["PageUp"] = 0x21, ["PageDown"] = 0x22, ["End"] = 0x23, ["Home"] = 0x24, ["Left"] = 0x25, ["Up"] = 0x26,
      ["Right"] = 0x27, ["Down"] = 0x28, ["Insert"] = 0x2D, ["Delete"] = 0x2E };
    internal static bool TryParse(string? text, out ushort[] result)
    {
        result = Array.Empty<ushort>();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 80) return false;
        string[] parts = text.Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length < 1 || parts.Length > 5) return false;
        var keys = new List<ushort>();
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (!Modifiers.TryGetValue(parts[i], out ushort mod) || keys.Contains(mod)) return false;
            keys.Add(mod);
        }
        string key = parts[^1].ToUpperInvariant();
        ushort vk;
        if (key.Length == 1 && ((key[0] >= 'A' && key[0] <= 'Z') || (key[0] >= '0' && key[0] <= '9'))) vk = (ushort)key[0];
        else if (key.StartsWith("F", StringComparison.Ordinal) && int.TryParse(key[1..], out int f) && f >= 1 && f <= 24) vk = (ushort)(0x70 + f - 1);
        else if (!Named.TryGetValue(key, out vk)) return false;
        keys.Add(vk); result = keys.ToArray(); return true;
    }
}
internal sealed class ShortcutDialog : Form
{
    internal string Shortcut { get; private set; }
    internal ShortcutDialog(string initial, Palette palette)
    {
        Shortcut = initial; Text = "Edit shortcut"; StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96); ClientSize = new Size(440, 252); FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false; Font = new Font("Segoe UI", 10f);
        BackColor = palette.Bg; ForeColor = palette.Ink;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(18) };
        foreach (int h in new[] { 28, 38, 64, 34, 44 }) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        Controls.Add(layout);
        layout.Controls.Add(new Label { Text = "Type a key or shortcut", AutoSize = true, Font = new Font("Segoe UI Semibold", 11f) }, 0, 0);
        var input = new TextBox { Text = initial, MaxLength = 80, Dock = DockStyle.Fill }; layout.Controls.Add(input, 0, 1);
        layout.Controls.Add(new Label { Text = "Examples: Ctrl+Shift+Tab, Win+E, F5, Alt+Left.\nUse letters, digits, F1–F24 or named navigation keys.", Dock = DockStyle.Fill }, 0, 2);
        var status = new Label { AutoSize = true, ForeColor = palette.Dark ? Color.LightSalmon : Color.Firebrick }; layout.Controls.Add(status, 0, 3);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Margin = Padding.Empty };
        var ok = new Button { Text = "Save", Size = new Size(90, 32), TextAlign = ContentAlignment.MiddleCenter }; var cancel = new Button { Text = "Cancel", Size = new Size(90, 32), TextAlign = ContentAlignment.MiddleCenter, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => { if (!Shortcuts.TryParse(input.Text, out _)) { status.Text = "Use one key and optional, unique modifiers."; return; } Shortcut = input.Text.Trim(); DialogResult = DialogResult.OK; Close(); };
        buttons.Controls.Add(ok); buttons.Controls.Add(cancel); layout.Controls.Add(buttons, 0, 4); AcceptButton = ok; CancelButton = cancel;
        input.BackColor = palette.Field; input.ForeColor = palette.Ink;
        foreach (var b in new[] { ok, cancel }) { b.FlatStyle = FlatStyle.Flat; b.BackColor = palette.Field; b.ForeColor = palette.Ink; b.FlatAppearance.BorderColor = palette.Border; b.UseVisualStyleBackColor = false; }
        Shown += (_, _) => { input.Focus(); input.SelectAll(); };
    }
}
