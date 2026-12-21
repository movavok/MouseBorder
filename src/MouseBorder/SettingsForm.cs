namespace MouseBorder;

internal sealed class SettingsForm : Form
{
    private readonly Button colorButton = new() { AutoSize = true, UseVisualStyleBackColor = false };
    private readonly NumericUpDown thickness;
    private readonly NumericUpDown duration;
    private readonly NumericUpDown opacity;
    private readonly CheckBox startup = new() { Text = "Start with Windows", AutoSize = true };
    private Color color;

    internal SettingsForm(AppSettings settings, Func<AppSettings, bool> save)
    {
        Text = "MouseBorder Settings";
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var fields = new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(14),
        };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        Controls.Add(fields);

        SetColor(ColorTranslator.FromHtml(settings.Color));
        colorButton.Click += (_, _) =>
        {
            using var picker = new ColorDialog { Color = color, FullOpen = true };
            if (picker.ShowDialog(this) == DialogResult.OK)
                SetColor(picker.Color);
        };

        thickness = Number(settings.Thickness, 1, 32);
        duration = Number(settings.Duration, 1, 120);
        opacity = Number(settings.Opacity, 5, 100);
        AddRow(fields, 0, "Border color", colorButton);
        AddRow(fields, 1, "Thickness (physical px)", thickness);
        AddRow(fields, 2, "Duration (seconds)", duration);
        AddRow(fields, 3, "Opacity (%)", opacity);
        startup.Checked = settings.StartWithWindows;
        fields.Controls.Add(startup, 0, 4);
        fields.SetColumnSpan(startup, 2);

        var ok = new Button { Text = "Save", AutoSize = true };
        var cancel = new Button { Text = "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, WrapContents = false };
        buttons.Controls.AddRange([ok, cancel]);
        fields.Controls.Add(buttons, 0, 5);
        fields.SetColumnSpan(buttons, 2);

        AcceptButton = ok;
        CancelButton = cancel;
        ok.Click += (_, _) =>
        {
            var updated = settings with
            {
                Color = colorButton.Text,
                Thickness = (int)thickness.Value,
                Duration = (int)duration.Value,
                Opacity = (int)opacity.Value,
                StartWithWindows = startup.Checked,
            };
            if (save(updated))
                Close();
        };
        cancel.Click += (_, _) => Close();
    }

    private void SetColor(Color value)
    {
        color = value;
        colorButton.Text = $"#{value.R:X2}{value.G:X2}{value.B:X2}";
        colorButton.BackColor = value;
        colorButton.ForeColor = value.GetBrightness() > 0.52f ? Color.Black : Color.White;
    }

    private static NumericUpDown Number(int value, int min, int max) =>
        new() { Minimum = min, Maximum = max, Value = value, Width = 80 };

    private static void AddRow(TableLayoutPanel fields, int row, string caption, Control field)
    {
        fields.Controls.Add(new Label { Text = caption, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 3, 12, 3) }, 0, row);
        fields.Controls.Add(field, 1, row);
    }
}
