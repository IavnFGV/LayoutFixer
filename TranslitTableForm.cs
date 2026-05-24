using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

public class TransliterationForm : Form
{
    private DataGridView _grid = null!;

    public TransliterationForm()
    {
        Text = "LayoutFixer - Transliteration Table";
        Size = new Size(580, 540);
        MinimumSize = new Size(420, 340);
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;
var main = new TableLayoutPanel
{
    Dock = DockStyle.Fill,
    RowCount = 3,
    ColumnCount = 1,
    Padding = new Padding(10)
};

main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
main.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
main.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));

Controls.Add(main);

_grid = new DataGridView
{
    Dock = DockStyle.Fill,
    AllowUserToAddRows = false,
    AllowUserToDeleteRows = false,
    ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
    ColumnHeadersHeight = 28,
    RowHeadersVisible = false,
    EnableHeadersVisualStyles = false,
    BackgroundColor = Color.FromArgb(28, 28, 28),
    GridColor = Color.FromArgb(60, 60, 60),
    BorderStyle = BorderStyle.None,

    DefaultCellStyle = new DataGridViewCellStyle
    {
        BackColor = Color.FromArgb(40, 40, 40),
        ForeColor = Color.White,
        SelectionBackColor = Color.FromArgb(0, 120, 212),
        SelectionForeColor = Color.White,
        Font = new Font("Consolas", 11),
        Alignment = DataGridViewContentAlignment.MiddleCenter
    },

    ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
    {
        BackColor = Color.FromArgb(50, 50, 50),
        ForeColor = Color.White,
        Font = new Font("Segoe UI", 9, FontStyle.Bold),
        Alignment = DataGridViewContentAlignment.MiddleCenter
    }
};

main.Controls.Add(_grid, 0, 0);

var btnPanel = new FlowLayoutPanel
{
    Dock = DockStyle.Fill,
    FlowDirection = FlowDirection.LeftToRight,
    Padding = new Padding(0, 6, 0, 0)
};

main.Controls.Add(btnPanel, 0, 1);

var lblPath = new Label
{
    Text = "File: " + TranslITMap.ConfigFilePath,
    AutoSize = false,
    Dock = DockStyle.Fill,
    ForeColor = Color.FromArgb(100, 100, 100),
    Font = new Font("Segoe UI", 8),
    TextAlign = ContentAlignment.MiddleLeft,
    Padding = new Padding(2, 0, 0, 0),
};

main.Controls.Add(lblPath, 0, 2);

AddBtn(btnPanel, "+ Row", (s, e) => _grid.Rows.Add());
AddBtn(btnPanel, "- Row", OnDeleteRow);
AddBtn(btnPanel, "+ Layout", OnAddColumn, 80);

btnPanel.Controls.Add(new Panel { Width = 20, Height = 1 });

AddBtn(btnPanel, "Reset", OnReset, 70);
AddBtn(btnPanel, "Save", OnSave, 60);
AddBtn(btnPanel, "Close", (s, e) => Close(), 60);

Load += (s, e) => LoadGrid();
    }

static void AddBtn(
    FlowLayoutPanel p,
    string text,
    EventHandler click,
    int width = 65)
{
    var b = new Button
    {
        Text = text,
        Width = width,
        Height = 30
    };

    b.Click += click;

    p.Controls.Add(b);
}

void LoadGrid()
{
    _grid.Columns.Clear();
    _grid.Rows.Clear();

    foreach (var layout in TranslITMap.Layouts)
        AddColumn(layout);

    foreach (var row in TranslITMap.Map)
    {
        var values = new object[_grid.Columns.Count];

        for (int i = 0; i < values.Length; i++)
            values[i] = i < row.Length ? row[i] : "";

        _grid.Rows.Add(values);
    }
}

void AddColumn(string name)
{
    _grid.Columns.Add(new DataGridViewTextBoxColumn
    {
        HeaderText = name,
        Name = name,
        Width = 80,
        MaxInputLength = 4,
        SortMode = DataGridViewColumnSortMode.NotSortable
    });
}

void OnDeleteRow(object? sender, EventArgs e)
{
    if (_grid.SelectedRows.Count > 0)
    {
        foreach (DataGridViewRow row in _grid.SelectedRows)
        {
            if (!row.IsNewRow)
                _grid.Rows.Remove(row);
        }
    }
    else if (_grid.CurrentCell != null)
    {
        _grid.Rows.RemoveAt(_grid.CurrentCell.RowIndex);
    }
}

void OnAddColumn(object? sender, EventArgs e)
{
    string? name = PromptInput(
        "New Layout",
        "Layout name (e.g. de, uk):"
    );

    if (string.IsNullOrWhiteSpace(name))
        return;

    AddColumn(name.Trim());
}

void OnSave(object? sender, EventArgs e)
{
    var layouts = new List<string>();

    foreach (DataGridViewColumn col in _grid.Columns)
        layouts.Add(col.HeaderText);

    var map = new List<string[]>();

    foreach (DataGridViewRow row in _grid.Rows)
    {
        if (row.IsNewRow)
            continue;

        bool hasContent = false;

        var vals = new string[_grid.Columns.Count];

        for (int i = 0; i < _grid.Columns.Count; i++)
        {
            vals[i] =
                row.Cells[i].Value?.ToString() ?? "";

            if (vals[i].Length > 0)
                hasContent = true;
        }

        if (hasContent)
            map.Add(vals);
    }

    TranslITMap.Layouts = layouts;
    TranslITMap.Map = map;

    TranslITMap.Save();

    MessageBox.Show(
        "Saved.",
        "LayoutFixer",
        MessageBoxButtons.OK,
        MessageBoxIcon.Information
    );
}

void OnReset(object? sender, EventArgs e)
{
    if (MessageBox.Show(
            "Reset to default ru/en table?",
            "LayoutFixer",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question
        ) == DialogResult.Yes)
    {
        TranslITMap.ResetToDefault();

        LoadGrid();
    }
}

static string? PromptInput(string title, string prompt)
{
    var dlg = new Form
    {
        Text = title,
        Size = new Size(300, 130),
        FormBorderStyle = FormBorderStyle.FixedDialog,
        MaximizeBox = false,
        MinimizeBox = false,
        StartPosition = FormStartPosition.CenterParent
    };

    var lbl = new Label
    {
        Text = prompt,
        AutoSize = true,
        Location = new Point(10, 12)
    };

    var txt = new TextBox
    {
        Location = new Point(10, 34),
        Width = 260
    };

    var btn = new Button
    {
        Text = "OK",
        DialogResult = DialogResult.OK,
        Location = new Point(190, 66),
        Width = 80
    };

    dlg.Controls.AddRange(new Control[] { lbl, txt, btn });

    dlg.AcceptButton = btn;

    return dlg.ShowDialog() == DialogResult.OK
        ? txt.Text.Trim()
        : null;
}
}
