using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using BusyGarden.Wpf;

namespace LayoutFixer.Screens;

/// <summary>Click, press a new combination. Esc leaves the old one.</summary>
internal sealed class HotkeyBox : TextBox
{
    private readonly App app;
    private bool choosing;

    /// <summary>The old combination is let go, a new one is awaited.</summary>
    internal bool Choosing => choosing;

    /// <summary>It is known whether Windows gave us the combination.</summary>
    internal event Action? Chosen;

    internal HotkeyBox(App app)
    {
        this.app = app;
        (IsReadOnly, Width, HorizontalAlignment, Text) = (true, 240, HorizontalAlignment.Left, app.Settings.HotkeyDisplayName());
        SetResourceReference(StyleProperty, "Field");
        InputMethod.SetIsInputMethodEnabled(this, false);
        this.Say(AutomationProperties.NameProperty, "keys.title");
        GotKeyboardFocus += (_, _) =>
        {
            if (!app.Demo) app.Keys.Release();
            choosing = true;
            Text = Ask;
        };
        LostKeyboardFocus += (_, _) => Finish();
    }

    private static string Ask => Speech.Text("keys.press");

    private static int Held => (System.Windows.Input.Keyboard.Modifiers.HasFlag(ModifierKeys.Control) ? AppSettings.Control : 0)
        | (System.Windows.Input.Keyboard.Modifiers.HasFlag(ModifierKeys.Alt) ? AppSettings.Alt : 0)
        | (System.Windows.Input.Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? AppSettings.Shift : 0);

    private static Key Pressed(KeyEventArgs e) => e.Key == Key.System ? e.SystemKey : e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;

    private static bool IsModifier(Key key) => key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var key = Pressed(e);
        if (!choosing || key == Key.Tab && (Held is 0 or AppSettings.Shift)) { base.OnPreviewKeyDown(e); return; }
        e.Handled = true;
        if (key == Key.Escape) Leave();
        else if (IsModifier(key)) Hold();
        else if (Held == 0) Text = Speech.Text("keys.more");
        else
        {
            (app.Settings.HotkeyModifiers, app.Settings.HotkeyVk) = (Held, KeyInterop.VirtualKeyFromKey(key));
            app.Settings.Save();
            Leave();
        }
    }

    // On to the next control: without the focus somewhere the keyboard would have to start from the top of the window.
    private void Leave()
    {
        Finish();
        if (!MoveFocus(new TraversalRequest(FocusNavigationDirection.Next))) System.Windows.Input.Keyboard.ClearFocus();
    }

    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        base.OnPreviewKeyUp(e);
        if (choosing && IsModifier(Pressed(e))) Hold();
    }

    private void Hold() => Text = Held == 0 ? Ask : string.Join("+", AppSettings.Names(Held)) + "+…";

    /// <summary>The settings may have changed elsewhere.</summary>
    internal void Refresh()
    {
        if (!choosing) Text = app.Settings.HotkeyDisplayName();
    }

    private void Finish()
    {
        if (!choosing) return;
        choosing = false;
        app.Register();
        Text = app.Settings.HotkeyDisplayName();
        Chosen?.Invoke();
    }
}
