using System;
using System.Drawing;
using System.Windows.Forms;

class ConvertForm : Form
{
    private TextBox _txtInput;
    private TextBox _txtOutput;

    public ConvertForm()
    {
        Text = "LayoutFixer - Transliterator";
        Size = new Size(680, 230);
        MinimumSize = new Size(420, 190);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(38, 38, 38);
        ForeColor = Color.White;

        _txtInput = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 12),
            BackColor = Color.FromArgb(50, 50, 50),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Dock = DockStyle.Fill,
            PlaceholderText = "Type or paste here..."
        };

        _txtOutput = new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            ReadOnly = true,
            Font = new Font("Consolas", 12),
            BackColor = Color.FromArgb(28, 28, 28),
            ForeColor = Color.FromArgb(80, 210, 100),
            BorderStyle = BorderStyle.FixedSingle,
            Dock = DockStyle.Fill,
        };

        // Swap: move output → input for re-conversion
        var btnSwap = new Button
        {
            Text = "⇄",
            Font = new Font("Segoe UI", 13),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(55, 55, 62),
            ForeColor = Color.FromArgb(180, 180, 180),
            Cursor = Cursors.Hand,
            Dock = DockStyle.Fill,
            TabStop = false,
        };

        btnSwap.FlatAppearance.BorderColor = Color.FromArgb(75, 75, 80);

        btnSwap.Click += (s, e) =>
        {
            _txtInput.Text = _txtOutput.Text;
            _txtInput.SelectAll();
            _txtInput.Focus();
        };

        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Padding = new Padding(10, 10, 10, 10),
            BackColor = Color.Transparent,
        };

        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 54));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));

        table.Controls.Add(_txtInput, 0, 0);
        table.Controls.Add(btnSwap, 1, 0);
        table.Controls.Add(_txtOutput, 2, 0);

        // Target layout selector bar
        var cmbTarget = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 82,
            Height = 22,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(55, 55, 60),
            ForeColor = Color.White,
        };

        RefreshTargetCombo(cmbTarget);

        cmbTarget.SelectedIndexChanged += (s, e) =>
        {
            TranslITMap.TargetLayout = cmbTarget.SelectedIndex == 0
                ? null
                : cmbTarget.SelectedItem?.ToString();

            TranslITMap.Save();
            _txtOutput.Text = Transliterate(_txtInput.Text);
        };

        var lblTarget = new Label
        {
            Text = "Target:",
            AutoSize = true,
            ForeColor = Color.FromArgb(140, 140, 140),
            Font = new Font("Segoe UI", 9),
            Padding = new Padding(0, 3, 5, 0),
        };

        var targetBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.FromArgb(32, 32, 34),
            Padding = new Padding(0, 5, 10, 0),
        };

        targetBar.Controls.Add(cmbTarget);
        targetBar.Controls.Add(lblTarget);

        var separator = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(58, 58, 63),
        };

        var outer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            BackColor = Color.Transparent,
        };

        outer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 1));
        outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        outer.Controls.Add(table, 0, 0);
        outer.Controls.Add(separator, 0, 1);
        outer.Controls.Add(targetBar, 0, 2);

        Controls.Add(outer);

        _txtInput.TextChanged += (s, e) =>
            _txtOutput.Text = Transliterate(_txtInput.Text);
    }

    void RefreshTargetCombo(ComboBox cmb)
    {
        cmb.Items.Clear();
        cmb.Items.Add("Auto");

        foreach (var l in TranslITMap.Layouts)
            cmb.Items.Add(l);

        cmb.SelectedIndex =
            TranslITMap.TargetLayout == null
                ? 0
                : Math.Max(0, TranslITMap.Layouts.IndexOf(TranslITMap.TargetLayout) + 1);
    }

    private static string Transliterate(string text) =>
        TranslITMap.Convert(text);

    public void Poke()
    {
        BringToFront();
        Activate();

        var lbl = new Label
        {
            Text = "\U0001F446 You're literally in the Transliterator \U0001F644  Type on the left!",
            AutoSize = false,
            Dock = DockStyle.Bottom,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(160, 70, 20),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Emoji", 10, FontStyle.Bold),
            Height = 34,
        };

        Controls.Add(lbl);
        lbl.BringToFront();

        var t = new System.Windows.Forms.Timer { Interval = 2500 };

        t.Tick += (s, e) =>
        {
            t.Stop();
            Controls.Remove(lbl);
            lbl.Dispose();
        };

        t.Start();
    }
}

