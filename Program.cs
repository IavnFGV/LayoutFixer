using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;

public class App : Form
{
    private Icon? _appIcon;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(
        IntPtr hWnd,
        int id,
        int fsModifiers,
        int vk
    );

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern void keybd_event(
        byte bVk,
        byte bScan,
        uint dwFlags,
        UIntPtr dwExtraInfo
    );

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(
        IntPtr hWnd,
        IntPtr lpdwProcessId
    );

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint idThread);

    [DllImport("user32.dll")]
    private static extern IntPtr LoadKeyboardLayout(
        string pwszKLID,
        uint Flags
    );

    [DllImport("user32.dll")]
    private static extern bool PostMessage(
        IntPtr hWnd,
        uint Msg,
        IntPtr wParam,
        IntPtr lParam
    );

    [DllImport("user32.dll")]
    private static extern bool SendMessage(
        IntPtr hWnd,
        uint Msg,
        IntPtr wParam,
        IntPtr lParam
    );

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(
        uint idAttach,
        uint idAttachTo,
        bool fAttach
    );

    [DllImport("user32.dll")]
    private static extern IntPtr GetFocus();

    [DllImport("user32.dll")]
    private static extern IntPtr SetFocus(IntPtr hWnd);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern int GetKeyboardLayoutList(
        int nBuff,
        [Out] IntPtr[]? lpList
    );

    [DllImport("user32.dll")]
    private static extern bool OpenClipboard(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll")]
    private static extern IntPtr GetClipboardData(uint uFormat);

[DllImport("user32.dll")]
private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

[DllImport("user32.dll")]
private static extern bool IsClipboardFormatAvailable(uint format);

[DllImport("kernel32.dll")]
private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

[DllImport("kernel32.dll")]
private static extern IntPtr GlobalLock(IntPtr hMem);

[DllImport("kernel32.dll")]
private static extern bool GlobalUnlock(IntPtr hMem);

[DllImport("kernel32.dll")]
private static extern IntPtr LoadLibrary(string lpFileName);

[DllImport("user32.dll")]
private static extern IntPtr SetWindowsHookEx(
    int idHook,
    LowLevelKeyboardProc fn,
    IntPtr hMod,
    uint threadId
);

[DllImport("user32.dll")]
private static extern bool UnhookWindowsHookEx(IntPtr hhk);

[DllImport("user32.dll")]
private static extern IntPtr CallNextHookEx(
    IntPtr hhk,
    int nCode,
    IntPtr wParam,
    IntPtr lParam
);

private delegate IntPtr LowLevelKeyboardProc(
    int nCode,
    IntPtr wParam,
    IntPtr lParam
);

private const int WH_KEYBOARD_LL = 13;
private const int WM_KEYDOWN = 0x0100;
private const int VK_RETURN = 0x0D;
private const int VK_ESCAPE = 0x1B;

const uint CF_UNICODETEXT = 13;
const uint GMEM_MOVEABLE = 0x0002;

[DllImport("user32.dll")]
private static extern bool SetForegroundWindow(IntPtr hWnd);

const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;
const uint KLF_ACTIVATE = 1;

const int WM_HOTKEY = 0x0312;
const uint KEYEVENTF_KEYUP = 0x0002;

const byte VK_CONTROL = 0x11;
const byte VK_V = 0x56;

private NotifyIcon tray;
private bool _busy = false;
private PreviewForm? _preview;
private IntPtr _kbHook = IntPtr.Zero;
private LowLevelKeyboardProc? _kbProc; // keep delegate alive - prevents GC

private static readonly string LogFile =
    Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "layoutfixer.log"
    );

private AppSettings _settings = AppSettings.Load();

public AppSettings Settings => _settings;

public void UnregisterCurrentHotKey() =>
    UnregisterHotKey(this.Handle, 1);

public void ReRegisterHotKey(int modifiers, int vk)
{
    UnregisterHotKey(this.Handle, 1);

    bool ok = RegisterHotKey(this.Handle, 1, modifiers, vk);

    Log(
        $"RegisterHotKey {_settings.HotkeyDisplayName()}: " +
        (ok ? "OK" : "FAILED (error: " + Marshal.GetLastWin32Error() + ")")
    );
}

static void Log(string msg)
{
    try
    {
        File.AppendAllText(
            LogFile,
            $"[{DateTime.Now:HH:mm:ss.fff}] {msg}\n",
            System.Text.Encoding.UTF8
        );
    }
    catch { }
}

static string? ClipboardGetText()
{
    if (!IsClipboardFormatAvailable(CF_UNICODETEXT))
        return null;

    for (int i = 0; i < 3; i++)
    {
        if (OpenClipboard(IntPtr.Zero))
        {
            try
            {
                IntPtr h = GetClipboardData(CF_UNICODETEXT);

                if (h == IntPtr.Zero)
                    return null;

                IntPtr p = GlobalLock(h);

                if (p == IntPtr.Zero)
                    return null;

                try
                {
                    return Marshal.PtrToStringUni(p);
                }
                finally
                {
                    GlobalUnlock(h);
                }
            }
            finally
            {
                CloseClipboard();
            }
        }

        System.Threading.Thread.Sleep(50);
    }

    return null;
}

static void ClipboardSetText(string text)
{
    byte[] bytes = System.Text.Encoding.Unicode.GetBytes(text + "\0");

    for (int i = 0; i < 3; i++)
    {
        if (OpenClipboard(IntPtr.Zero))
        {
            try
            {
                EmptyClipboard();

                IntPtr hMem = GlobalAlloc(
                    GMEM_MOVEABLE,
                    (UIntPtr)bytes.Length
                );
                    IntPtr ptr = GlobalLock(hMem)!;

                    Marshal.Copy(bytes, 0, ptr, bytes.Length);

                    GlobalUnlock(hMem);
                    SetClipboardData(CF_UNICODETEXT, hMem);

                    return;
                }
                finally
                {
                    CloseClipboard();
                }
            }

            System.Threading.Thread.Sleep(50);
        }
    }

    static void ClipboardClear()
    {
        for (int i = 0; i < 3; i++)
        {
            if (OpenClipboard(IntPtr.Zero))
            {
                try
                {
                    EmptyClipboard();
                    return;
                }
                finally
                {
                    CloseClipboard();
                }
            }

            System.Threading.Thread.Sleep(50);
        }
    }

    public App()
    {
        ShowInTaskbar = false;
        WindowState = FormWindowState.Minimized;
        Opacity = 0;

        tray = new NotifyIcon();

        tray.Text =
            "LayoutFixer v" +
            (System.Reflection.Assembly
                .GetExecutingAssembly()
                .GetName()
                .Version?
                .ToString(2) ?? "?");

        _appIcon = LoadAppIcon();
        tray.Icon = _appIcon;
        this.Icon = _appIcon;

        tray.Visible = true;

        var menu = new ContextMenuStrip();

        menu.Items.Add("Transliterator", null, (s, e) =>
        {
            var f = new ConvertForm();

            if (this.Icon != null)
                f.Icon = this.Icon;

            f.Show();
        });

        menu.Items.Add("Settings", null, (s, e) =>
        {
            var f = new SettingsForm(this);

            if (this.Icon != null)
                f.Icon = this.Icon;

            f.Show();
        });

        var startupItem = new ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = true,
            Checked = StartupRegistration.IsEnabled()
        };

        startupItem.Click += (s, e) =>
        {
            bool requestedState = startupItem.Checked;
            if (!StartupRegistration.SetEnabled(requestedState))
                startupItem.Checked = StartupRegistration.IsEnabled();
        };

        menu.Opening += (s, e) =>
        {
            startupItem.Checked = StartupRegistration.IsEnabled();
        };

        menu.Items.Add(startupItem);

        menu.Items.Add("-");

        menu.Items.Add("Exit", null, (s, e) =>
        {
            Log("=== LayoutFixer stopped ===");

            if (_kbHook != IntPtr.Zero)
                UnhookWindowsHookEx(_kbHook);

            tray.Visible = false;
            _appIcon?.Dispose();

            Application.Exit();
        });

        tray.ContextMenuStrip = menu;

        Load += (s, e) =>
        {
            this.Hide();

            Log("=== LayoutFixer started ===");

            bool ok = RegisterHotKey(
                this.Handle,
                1,
                _settings.HotkeyModifiers,
                _settings.HotkeyVk
            );

            Log(
                $"RegisterHotKey {_settings.HotkeyDisplayName()}: " +
                (ok
                    ? "OK"
                    : "FAILED (error: " +
                      Marshal.GetLastWin32Error() +
                      $") handle={this.Handle}")
            );

            _kbProc = KeyboardHookCallback;

            _kbHook = SetWindowsHookEx(
                WH_KEYBOARD_LL,
                _kbProc,
                LoadLibrary("user32.dll"),
                0
            );

            Log(
                $"KeyboardHook: " +
                (_kbHook != IntPtr.Zero ? "OK" : "FAILED")
            );
        };
    }

    private static Icon LoadAppIcon()
    {
        string iconPath = Path.Combine(AppContext.BaseDirectory, "app.ico");

        if (File.Exists(iconPath))
            return new Icon(iconPath);

        try
        {
            var exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (exeIcon != null)
                return exeIcon;
        }
        catch
        {
        }

        return SystemIcons.Information;
    }

    protected override bool ShowWithoutActivation => true;

    private IntPtr KeyboardHookCallback(
        int nCode,
        IntPtr wParam,
        IntPtr lParam
    )
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
        {
            int vk = Marshal.ReadInt32(lParam);

            if ((vk == VK_RETURN || vk == VK_ESCAPE)
                && _preview != null
                && !_preview.IsDisposed
                && _preview.Visible)
            {
                _preview.Close();
                return (IntPtr)1; // swallow key
            }
        }

        return CallNextHookEx(_kbHook, nCode, wParam, lParam);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == 1)
        {
            FixLayout();
        }

        base.WndProc(ref m);
    }

    static ushort? GetLanguageId(string layout)
    {
        return layout.Trim().ToLowerInvariant() switch
        {
            "en" => 0x0409,
            "ru" => 0x0419,
            "uk" or "ua" => 0x0422,
            _ => null
        };
    }

    static bool HasLanguage(IntPtr keyboardLayout, ushort languageId) =>
        unchecked((ushort)keyboardLayout.ToInt64()) == languageId;

    void SwitchLayout(string? destinationLayout)
    {
        try
        {
            IntPtr hwnd = GetForegroundWindow();

            uint targetThread =
                GetWindowThreadProcessId(hwnd, IntPtr.Zero);

            uint ourThread = GetCurrentThreadId();

            IntPtr current =
                GetKeyboardLayout(targetThread);

            int count = GetKeyboardLayoutList(0, null);

            IntPtr[] layouts = new IntPtr[count];

            GetKeyboardLayoutList(count, layouts);

            if (layouts.Length == 0)
            {
                Log("SwitchLayout: no installed layouts");
                return;
            }

            int idx = Array.IndexOf(layouts, current);

            ushort? languageId = destinationLayout == null
                ? null
                : GetLanguageId(destinationLayout);

            IntPtr next = languageId == null
                ? layouts[(Math.Max(idx, -1) + 1) % layouts.Length]
                : Array.Find(
                    layouts,
                    hkl => HasLanguage(hkl, languageId.Value)
                );

            if (next == IntPtr.Zero)
            {
                Log($"SwitchLayout: '{destinationLayout}' is not installed");
                return;
            }

            if (next == current)
            {
                Log($"SwitchLayout: already '{destinationLayout}'");
                return;
            }

            // Try WM_INPUTLANGCHANGEREQUEST to focused child control
            AttachThreadInput(ourThread, targetThread, true);

            IntPtr focused = GetFocus();

            AttachThreadInput(ourThread, targetThread, false);

            IntPtr target =
                focused != IntPtr.Zero
                    ? focused
                    : hwnd;

            SendMessage(
                target,
                WM_INPUTLANGCHANGEREQUEST,
                IntPtr.Zero,
                next
            );

            PostMessage(
                target,
                WM_INPUTLANGCHANGEREQUEST,
                IntPtr.Zero,
                next
            );

            // Check if layout actually changed
            System.Threading.Thread.Sleep(100);

            IntPtr after =
                GetKeyboardLayout(
                    GetWindowThreadProcessId(hwnd, IntPtr.Zero)
                );

            bool switched = languageId == null
                ? after != current
                : HasLanguage(after, languageId.Value);

            if (!switched)
            {
                Log("WM_INPUTLANGCHANGEREQUEST ignored - fallback Win+Space");

                for (int attempt = 0; attempt < layouts.Length; attempt++)
                {
                    SimulateWinSpace();
                    System.Threading.Thread.Sleep(100);

                    after = GetKeyboardLayout(
                        GetWindowThreadProcessId(hwnd, IntPtr.Zero)
                    );

                    switched = languageId == null
                        ? after != current
                        : HasLanguage(after, languageId.Value);

                    if (switched)
                        break;
                }
            }

            if (switched)
            {
                Log(
                    $"Layout: {idx} -> {Array.IndexOf(layouts, after)} " +
                    $"('{destinationLayout ?? "next"}', of {count})"
                );
            }
            else
            {
                Log($"SwitchLayout FAILED: could not select '{destinationLayout ?? "next"}'");
            }
        }
        catch (Exception ex)
        {
            Log($"SwitchLayout ERROR: {ex.Message}");
        }
    }

    void SimulateWinSpace()
    {
        const byte VK_LWIN = 0x5B;
        const byte VK_SPACE = 0x20;

        keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
        keybd_event(VK_SPACE, 0, 0, UIntPtr.Zero);

        keybd_event(
            VK_SPACE,
            0,
            KEYEVENTF_KEYUP,
            UIntPtr.Zero
        );

        keybd_event(
            VK_LWIN,
            0,
            KEYEVENTF_KEYUP,
            UIntPtr.Zero
        );
    }

    void SimulateCtrlV()
    {
        keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
        keybd_event(VK_V, 0, 0, UIntPtr.Zero);

        keybd_event(
            VK_V,
            0,
            KEYEVENTF_KEYUP,
            UIntPtr.Zero
        );

        keybd_event(
            VK_CONTROL,
            0,
            KEYEVENTF_KEYUP,
            UIntPtr.Zero
        );
    }

    void FixLayout()
    {
        if (_busy)
        {
            Log("Busy, ignoring");
            return;
        }

        _busy = true;

        Log("--- FixLayout triggered ---");

        try
        {
            // If user pressed hotkey while the Transliterator window is in focus - troll them
            IntPtr fgHwnd = GetForegroundWindow();

            foreach (Form f in Application.OpenForms)
            {
                if (f is ConvertForm cf && f.IsHandleCreated && f.Handle == fgHwnd)
                {
                    cf.Poke();
                    return;
                }
            }

            string? text = ClipboardGetText();

            Log($"Clipboard: \"{text ?? "<null>"}\"");

            if (string.IsNullOrWhiteSpace(text))
            {
                Log("Nothing in clipboard");

                tray.ShowBalloonTip(
                    3000,
                    "LayoutFixer",
                    $"Copy text first, then press {_settings.HotkeyDisplayName()}.",
                    ToolTipIcon.Info
                );

                return;
            }

            string converted = ConvertText(text, out string? destinationLayout);

            Log($"Converted to '{destinationLayout ?? "unknown"}': \"{converted}\"");

            ClipboardSetText(converted);

            SwitchLayout(destinationLayout);

            if (_preview == null || _preview.IsDisposed)
            {
                _preview = new PreviewForm();

                _preview.FormClosed += (_, __) => _preview = null;

                var cur = System.Windows.Forms.Cursor.Position;
                var scr = Screen.FromPoint(cur);

                _preview.Location = new System.Drawing.Point(
                    Math.Min(cur.X + 12, scr.WorkingArea.Right - 480),
                    Math.Min(cur.Y + 20, scr.WorkingArea.Bottom - 100)
                );

                _preview.Show();
            }

            _preview.SetContent(text, converted);

            Log("Done");
        }
        catch (Exception ex)
        {
            Log($"ERROR: {ex}");
        }
        finally
        {
            _busy = false;
        }
    }

    string ConvertText(string text, out string? destinationLayout) =>
        TranslITMap.Convert(text, out destinationLayout);

    [STAThread]
    public static void Main()
    {
        Application.Run(new App());
    }
}
