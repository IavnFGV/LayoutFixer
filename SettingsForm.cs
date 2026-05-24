using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32.TaskScheduler;

public class SettingsForm : Form
{
    const string TaskName = "LayoutFixer";

    private readonly App _app;
    private CheckBox chkAutostart;
    private Button btnOpenLog;
    private Button btnClose;

    public SettingsForm(App app)
    {
        _app = app;

        Text =
            "LayoutFixer v" +
            (System.Reflection.Assembly
                .GetExecutingAssembly()
                .GetName()
                .Version?
                .ToString(2) ?? "?") +
            " - Settings";

        Size = new System.Drawing.Size(420, 290);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            RowCount = 8,
            ColumnCount = 1,
        };

        Controls.Add(layout);

        // --- Autostart
        chkAutostart = new CheckBox
        {
            Text = "Start with Windows (Task Scheduler)",
            AutoSize = true,
            Checked = IsTaskRegistered()
        };

        chkAutostart.CheckedChanged += OnAutostartChanged;

        layout.Controls.Add(chkAutostart);

        // --- Hotkey
        var lblHotkey = new Label
        {
            Text = "Hotkey:",
            AutoSize = true,
            Font = new System.Drawing.Font(
                Font,
                System.Drawing.FontStyle.Bold
            ),
            Margin = new Padding(0, 10, 0, 2)
        };

        layout.Controls.Add(lblHotkey);

        var txtHotkey = new TextBox
        {
            Text = _app.Settings.HotkeyDisplayName(),
            ReadOnly = true,
            Width = 220,
            Margin = new Padding(0, 0, 0, 0)
        };

        txtHotkey.Enter += (s, e) =>
        {
            _app.UnregisterCurrentHotKey();
            txtHotkey.Text = "Press new hotkey...";
        };

        txtHotkey.PreviewKeyDown += (s, e) =>
        {
            e.IsInputKey = true;
        };

        static string ModText(int m)
        {
            var p = new System.Collections.Generic.List<string>();

            if ((m & 0x0002) != 0) p.Add("Ctrl");
            if ((m & 0x0001) != 0) p.Add("Alt");
            if ((m & 0x0004) != 0) p.Add("Shift");
            if ((m & 0x0008) != 0) p.Add("Win");

            return string.Join(" + ", p);
        }

        static bool IsModifierKey(Keys k) =>
               k == Keys.ControlKey || k == Keys.LControlKey || k == Keys.RControlKey
            || k == Keys.Menu       || k == Keys.LMenu       || k == Keys.RMenu
            || k == Keys.ShiftKey   || k == Keys.LShiftKey   || k == Keys.RShiftKey
            || k == Keys.LWin       || k == Keys.RWin;

        static int CurrentMods(Keys modifiers)
        {
            return
                ((modifiers & Keys.Control) != 0 ? 0x0002 : 0) |
                ((modifiers & Keys.Alt)     != 0 ? 0x0001 : 0) |
                ((modifiers & Keys.Shift)   != 0 ? 0x0004 : 0);
        }

        txtHotkey.KeyDown += (s, e) =>
        {
            e.SuppressKeyPress = true;

            var key = e.KeyCode;

            if (key == Keys.Escape)
            {
                _app.ReRegisterHotKey(
                    _app.Settings.HotkeyModifiers,
                    _app.Settings.HotkeyVk
                );

                txtHotkey.Text = _app.Settings.HotkeyDisplayName();

                ActiveControl = null;

                return;
            }

            int mods = CurrentMods(e.Modifiers);

            // Modifier-only press -> show live preview
            if (IsModifierKey(key))
            {
                txtHotkey.Text =
                    mods != 0
                        ? ModText(mods) + " + ..."
                        : "Press new hotkey...";

                return;
            }

            if (mods == 0)
            {
                txtHotkey.Text =
                    "Need modifier (Ctrl / Alt / Shift)";

                return;
            }

            _app.Settings.HotkeyModifiers = mods;
            _app.Settings.HotkeyVk = (int)key;

            _app.Settings.Save();

            _app.ReRegisterHotKey(mods, (int)key);

            txtHotkey.Text =
                _app.Settings.HotkeyDisplayName();

            ActiveControl = null;
        };

        txtHotkey.KeyUp += (s, e) =>
        {
            if (!IsModifierKey(e.KeyCode))
                return;

            int mods = CurrentMods(Control.ModifierKeys);

            txtHotkey.Text =
                mods != 0
                    ? ModText(mods) + " + ..."
                    : "Press new hotkey...";
        };

        txtHotkey.Leave += (s, e) =>
        {
            _app.ReRegisterHotKey(
                _app.Settings.HotkeyModifiers,
                _app.Settings.HotkeyVk
            );

            txtHotkey.Text =
                _app.Settings.HotkeyDisplayName();
        };

        layout.Controls.Add(txtHotkey);

        // --- Buttons
        var btnPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Margin = new Padding(0, 12, 0, 0)
        };

        layout.Controls.Add(btnPanel);

        btnClose = new Button
        {
            Text = "Close",
            Width = 80
        };

        btnClose.Click += (s, e) => Close();

        btnPanel.Controls.Add(btnClose);

        btnOpenLog = new Button
        {
            Text = "Open Log",
            Width = 90
        };

        btnOpenLog.Click += OnOpenLog;

        btnPanel.Controls.Add(btnOpenLog);

        var btnUnregister = new Button
        {
            Text = "Unregister task",
            Width = 110
        };

        btnUnregister.Click += OnUnregister;

        btnPanel.Controls.Add(btnUnregister);

        var btnTable = new Button
        {
            Text = "Edit Table",
            Width = 90
        };

        btnTable.Click += (s, e) =>
        {
            var f = new TransliterationForm();

            if (this.Icon != null)
                f.Icon = this.Icon;

            f.Show();
        };

        btnPanel.Controls.Add(btnTable);
    }

    static bool IsTaskRegistered()
    {
        try
        {
            using var ts = new TaskService();

            return ts.FindTask(TaskName) != null;
        }
        catch
        {
            return false;
        }
    }

    void OnAutostartChanged(object? sender, EventArgs e)
    {
        try
        {
            if (chkAutostart.Checked)
                RegisterTask();
            else
                UnregisterTask();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Error: " + ex.Message,
                "LayoutFixer",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );

            chkAutostart.CheckedChanged -= OnAutostartChanged;
            chkAutostart.Checked = !chkAutostart.Checked;
            chkAutostart.CheckedChanged += OnAutostartChanged;
        }
    }

    static void RegisterTask()
{
    string exe = Process.GetCurrentProcess().MainModule?.FileName
                 ?? AppContext.BaseDirectory + "LayoutFixer.exe";

    using var ts = new TaskService();

    var td = ts.NewTask();

    td.Settings.ExecutionTimeLimit = TimeSpan.Zero;
    td.Settings.RestartCount = 10;
    td.Settings.RestartInterval = TimeSpan.FromMinutes(1);
    td.Settings.MultipleInstances = TaskInstancesPolicy.IgnoreNew;

    td.Triggers.Add(new LogonTrigger { UserId = Environment.UserName });
    td.Actions.Add(new ExecAction(exe));

    ts.RootFolder.RegisterTaskDefinition(TaskName, td);
}

static void UnregisterTask()
{
    using var ts = new TaskService();

    ts.RootFolder.DeleteTask(TaskName, false);
}

void OnUnregister(object? sender, EventArgs e)
{
    if (MessageBox.Show(
            "Remove LayoutFixer from Task Scheduler?",
            "LayoutFixer",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question
        ) == DialogResult.Yes)
    {
        try
        {
            UnregisterTask();

            chkAutostart.CheckedChanged -= OnAutostartChanged;
            chkAutostart.Checked = false;
            chkAutostart.CheckedChanged += OnAutostartChanged;

            MessageBox.Show(
                "Task removed.",
                "LayoutFixer",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Error: " + ex.Message,
                "LayoutFixer",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }
}

void OnOpenLog(object? sender, EventArgs e)
{
    string log =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "layoutfixer.log"
        );

    if (File.Exists(log))
        Process.Start("notepad.exe", log);
    else
        MessageBox.Show(
            "Log file not found:\n" + log,
            "LayoutFixer",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information
        );
}
}
