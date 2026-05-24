using System;
using System.Drawing;
using System.Windows.Forms;

class PreviewForm : Form
{
    private Label _lblOriginal;
    private Label _lblConverted;
    private System.Windows.Forms.Timer _timer;

    public PreviewForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(28, 28, 28);
        Padding = new Padding(12, 10, 12, 12);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        _lblOriginal = new Label
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(160, 160, 160),
            Font = new Font("Consolas", 10),
        };

        _lblConverted = new Label
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(80, 210, 100),
            Font = new Font("Consolas", 11, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Padding = new Padding(0, 3, 0, 0),
        };

        var lblHint = new Label
        {
            Text = "Ctrl+V = paste  •  Enter/Esc = dismiss  •  Ctrl+Alt+F8 = next layout",
            AutoSize = true,
            ForeColor = Color.FromArgb(85, 85, 85),
            Font = new Font("Segoe UI", 8),
            Padding = new Padding(0, 6, 0, 0),
        };

        var btnClose = new Label
        {
            Text = "✕",
            AutoSize = true,
            ForeColor = Color.FromArgb(100, 100, 100),
            Font = new Font("Segoe UI", 9),
            Cursor = Cursors.Hand,
            Margin = new Padding(8, 0, 0, 0),
        };

        btnClose.Click += (s, e) => Close();

        btnClose.MouseEnter += (s, e) =>
            ((Label)s!).ForeColor = Color.White;

        btnClose.MouseLeave += (s, e) =>
            ((Label)s!).ForeColor = Color.FromArgb(100, 100, 100);

        // Top row: original text + close button side by side
        var topRow = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            WrapContents = false,
        };

        topRow.Controls.Add(_lblOriginal);
        topRow.Controls.Add(btnClose);

        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            WrapContents = false,
        };

        panel.Controls.Add(topRow);
        panel.Controls.Add(_lblConverted);
        panel.Controls.Add(lblHint);
        Controls.Add(panel);

        void onClose(object? s, EventArgs e) => Close();

        _lblOriginal.Click += onClose;
        _lblConverted.Click += onClose;
        panel.Click += onClose;
        topRow.Click += onClose;

        _timer = new System.Windows.Forms.Timer { Interval = 4000 };

        _timer.Tick += (s, e) =>
        {
            _timer.Stop();

            if (!IsDisposed)
                Close();
        };

        _timer.Start();
    }

    protected override bool ShowWithoutActivation => true;

    public void SetContent(string original, string converted)
    {
        const int max = 60;

        _lblOriginal.Text =
            original.Length > max
                ? original[..max] + "…"
                : original;

        _lblConverted.Text =
            converted.Length > max
                ? converted[..max] + "…"
                : converted;

        _timer.Stop();
        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        using var pen = new Pen(Color.FromArgb(60, 60, 60));

        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}

