using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Knobly;

internal sealed class MacroStep
{
    public string Kind { get; set; } = "Shortcut";
    public string Value { get; set; } = "";
}
internal static class MacroRules
{
    internal const int MaxSteps = 12;
    internal static bool Valid(IReadOnlyList<MacroStep>? steps, out string error)
    {
        error = "Add at least one step (maximum 12).";
        if (steps == null || steps.Count == 0 || steps.Count > MaxSteps) return false;
        int totalDelay = 0;
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i]; error = $"Step {i + 1}: ";
            if (step == null || step.Value == null) { error += "Missing value."; return false; }
            switch (step.Kind)
            {
                case "Shortcut":
                    if (!Shortcuts.TryParse(step.Value, out _)) { error += "Use a valid key or shortcut, e.g. Ctrl+A."; return false; }
                    break;
                case "Delay":
                    if (!int.TryParse(step.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int ms) || ms < 0 || ms > 5000) { error += "Enter 0–5000 milliseconds."; return false; }
                    totalDelay += ms; break;
                case "Text":
                    if (step.Value.Length == 0 || step.Value.Length > 300 || step.Value.Any(char.IsControl)) { error += "Enter 1–300 printable characters on one line."; return false; }
                    break;
                default: error += "Unknown action."; return false;
            }
        }
        if (totalDelay > 30000) { error = "Combined delays cannot exceed 30 seconds."; return false; }
        error = ""; return true;
    }
}
internal sealed class MacroDialog : Form
{
    internal List<MacroStep> Steps { get; private set; }
    private readonly ListBox _list = new();
    private readonly TextBox _value = new();
    private readonly Label _hint = new(), _status = new();
    private readonly Palette _palette;
    private bool _refreshing;
    internal MacroDialog(List<MacroStep> initial, Palette palette)
    {
        _palette = palette;
        Steps = initial.Select(s => new MacroStep { Kind = s.Kind, Value = s.Value }).ToList();
        Text = "Knobly · Press macro"; StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96,96); ClientSize = new Size(520, 448);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
        Font = new Font("Segoe UI", 10f); BackColor = palette.Bg; ForeColor = palette.Ink;
        var heading = new Label { Text = "Press macro", Font = new Font("Segoe UI Semibold", 16f), AutoSize = true, Location = new Point(18, 13) }; Controls.Add(heading);
        var detail = new Label { Text = "Runs once per press in the active app. OFF cancels remaining steps.", AutoSize = true, ForeColor = palette.Muted, Font = new Font("Segoe UI", 9f), Location = new Point(20, 47) }; Controls.Add(detail);
        var addKey = ButtonAt("+ Shortcut", 20, 78, 112, () => Add("Shortcut", "Ctrl+A"));
        var addDelay = ButtonAt("+ Delay", 140, 78, 98, () => Add("Delay", "100"));
        var addText = ButtonAt("+ Text", 246, 78, 98, () => Add("Text", ""));
        _list.SetBounds(20, 119, 391, 150); _list.BackColor = palette.Panel; _list.ForeColor = palette.Ink; _list.BorderStyle = BorderStyle.FixedSingle; _list.IntegralHeight = false; _list.AccessibleName = "Macro steps";
        Controls.Add(_list);
        ButtonAt("Up", 419, 119, 81, () => Move(-1)); ButtonAt("Down", 419, 157, 81, () => Move(1)); ButtonAt("Remove", 419, 195, 81, Remove);
        _hint.SetBounds(20, 280, 480, 24); _hint.ForeColor = palette.Muted; Controls.Add(_hint);
        _value.SetBounds(20, 308, 480, 30); _value.BackColor = palette.Field; _value.ForeColor = palette.Ink; _value.BorderStyle = BorderStyle.FixedSingle; _value.AccessibleName = "Selected step value"; Controls.Add(_value);
        _status.SetBounds(20, 346, 480, 43); _status.ForeColor = palette.Muted; _status.Font = new Font("Segoe UI", 9f); Controls.Add(_status);
        var cancel = ButtonAt("Cancel", 306, 401, 90, () => { DialogResult = DialogResult.Cancel; Close(); });
        cancel.DialogResult = DialogResult.Cancel; CancelButton = cancel;
        var save = ButtonAt("Save macro", 404, 401, 96, () => { if (!MacroRules.Valid(Steps, out string error)) { _status.Text = error; return; } DialogResult = DialogResult.OK; Close(); });
        _list.SelectedIndexChanged += (_, _) => { if (!_refreshing) ShowStep(); };
        _value.TextChanged += (_, _) => { if (_refreshing || _list.SelectedIndex < 0) return; int i = _list.SelectedIndex; Steps[i].Value = _value.Text; _refreshing = true; _list.Items[i] = Display(i); _list.SelectedIndex = i; _refreshing = false; Check(); };
        RefreshList(Steps.Count > 0 ? 0 : -1);
    }
    private SurfaceButton ButtonAt(string text, int x, int y, int width, Action action)
    {
        var b = new SurfaceButton { Text = text, Palette = _palette, BackColor = _palette.Bg, ForeColor = _palette.Ink, Font = new Font("Segoe UI", 9f) };
        b.SetBounds(x, y, width, 32); b.Click += (_, _) => action(); Controls.Add(b); return b;
    }
    private string Display(int index)
    {
        var s = Steps[index]; string value = s.Value.Length > 34 ? s.Value[..34] + "…" : s.Value;
        return $"{index+1}.  {s.Kind}   ·   {value}{(s.Kind == "Delay" ? " ms" : "")}";
    }
    private void RefreshList(int index)
    {
        _refreshing = true; _list.Items.Clear(); for (int i = 0; i < Steps.Count; i++) _list.Items.Add(Display(i));
        _list.SelectedIndex = index; _refreshing = false; ShowStep();
    }
    private void ShowStep()
    {
        _refreshing = true; int i = _list.SelectedIndex; _value.Enabled = i >= 0;
        if (i < 0) { _hint.Text = "Add a step to begin."; _value.Text = ""; }
        else
        {
            var step = Steps[i]; _value.MaxLength = step.Kind == "Text" ? 300 : step.Kind == "Delay" ? 5 : 80;
            _hint.Text = step.Kind switch { "Delay" => "Delay in milliseconds (1000 = 1 second)", "Text" => "Text to type into the active application", _ => "Key or shortcut, e.g. Ctrl+Shift+Tab or Enter" };
            _value.Text = step.Value;
        }
        _refreshing = false; Check();
    }
    private void Add(string kind, string value)
    {
        if (Steps.Count >= MacroRules.MaxSteps) { _status.Text = "Maximum 12 steps."; return; }
        Steps.Add(new MacroStep { Kind = kind, Value = value }); RefreshList(Steps.Count-1); _value.Focus(); _value.SelectAll();
    }
    private void Move(int offset)
    {
        int i = _list.SelectedIndex, j = i + offset; if (i < 0 || j < 0 || j >= Steps.Count) return;
        (Steps[i], Steps[j]) = (Steps[j], Steps[i]); RefreshList(j);
    }
    private void Remove()
    {
        int i = _list.SelectedIndex; if (i < 0) return; Steps.RemoveAt(i); RefreshList(Math.Min(i, Steps.Count-1));
    }
    private void Check() { _status.Text = MacroRules.Valid(Steps, out string error) ? $"{Steps.Count} of {MacroRules.MaxSteps} steps · Ready to save" : error; }
}
