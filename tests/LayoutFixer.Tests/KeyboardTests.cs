using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using BusyGarden.Wpf;
using LayoutFixer.Screens;
using Xunit;
using static LayoutFixer.Tests.Screen;

namespace LayoutFixer.Tests;

/// <summary>style/rules.md, look-access: everything is done from the keyboard, the focus is seen, everything has a name.</summary>
[Collection("Folder")]
public sealed class KeyboardTests(Screen screen)
{
    /// <summary>What Busy Garden 0.7.0 does not do yet. The lists are exact: with a new version they must become shorter.</summary>
    private static readonly string[] Header = ["no frame: Button «Закрыть окно» PART_Close", "no frame: Button «Свернуть окно» PART_Hide"];
    private const string Attach = "cut: Button «Прикрепить скриншот» AttachButton", Link = "cut: Button «Исходный код» ";

    [Fact]
    public void TabGoesThroughEverySection() => screen.Run(app =>
    {
        var window = Open(app);
        for (var section = 0; section < window.Count; section++)
        {
            window.Section = section;
            if (section == 3) window.AskToReset();
            string[] known = [.. Header, .. section switch { 5 => new[] { Attach }, 6 => [Link], _ => [] }];
            Assert.Equal(known.Order(), Around(window).Order());
        }
        window.Close();
    });

    [Fact]
    public void WindowForTypingWorksWithoutMouse() => screen.Run(_ =>
    {
        var window = Pictures.Aside(new TextWindow());
        Assert.Equal(Header[..1], Around(window));
        window.Input.Text = "ghbdtn";
        Named<Button>(window, "Перенести результат налево").Focus();
        Press(window, Key.Enter);
        Assert.Equal("привет", window.Input.Text);
        Assert.Same(window.Input, Keyboard.FocusedElement);
        Named<ComboBox>(window, "В какую раскладку").Focus();
        Press(window, Key.Down);
        Assert.Equal("ru", TranslITMap.TargetLayout);
        Press(window, Key.Up);
        Assert.Null(TranslITMap.TargetLayout);
        Press(window, Key.Escape);
        Assert.False(window.IsVisible);
    });

    [Fact]
    public void KeysDoTheirWorkInTheSettings() => screen.Run(app =>
    {
        var window = Open(app);
        Inside<ListBoxItem>(window).First().Focus();
        for (var section = 1; section < window.Count; section++) { Press(window, Key.Down); Assert.Equal(section, window.Section); }

        // The combination: Esc leaves the old one and goes on, not to the top of the window.
        window.Section = 0;
        Settle();
        var keys = Inside<HotkeyBox>(window).Single();
        keys.Focus();
        Assert.Equal("Нажмите новое сочетание…", keys.Text);
        Press(window, Key.K);
        Assert.Equal("Нужна ещё Ctrl, Alt или Shift", keys.Text);
        Press(window, Key.Escape);
        Assert.Equal("Ctrl+Alt+F8", keys.Text);
        var hint = Named<CheckBox>(window, "Показывать исправленное слово рядом с текстом");
        Assert.Same(hint, Keyboard.FocusedElement);
        Press(window, Key.Space);
        Assert.False(app.Settings.ShowHint);
        Press(window, Key.Space);
        Assert.True(app.Settings.ShowHint);

        // The question: Esc and Enter on «Оставить» change nothing and give the focus back.
        window.Section = 3;
        Settle();
        var reset = Named<Button>(window, "Вернуть как было");
        foreach (var no in new[] { Key.Escape, Key.Enter })
        {
            reset.Focus();
            Press(window, Key.Enter);
            Assert.Same(Named<Button>(window, "Оставить"), Keyboard.FocusedElement);
            Press(window, no);
            Assert.Same(reset, Keyboard.FocusedElement);
            Assert.True(window.IsVisible);
        }

        // The table.
        window.Section = 2;
        Settle();
        var page = Inside<TablePage>(window).Single();
        Button[] Rows() => [.. Inside<Button>(page).Where(button => Name(button) == "Удалить строку")];
        var count = Rows().Length;
        Rows()[1].Focus();
        Press(window, Key.Enter);
        Assert.Equal(count - 1, Rows().Length);
        Assert.Same(Rows()[1], Keyboard.FocusedElement);
        Named<Button>(page, "Добавить строку").Focus();
        Press(window, Key.Enter);
        Assert.Equal("ru", Name((FrameworkElement)Keyboard.FocusedElement));
        var layout = Named<TextBox>(page, "Имя новой раскладки, например de");
        layout.Focus();
        layout.Text = "de";
        Press(window, Key.Enter);
        Assert.Contains(Inside<TextBlock>(page), block => block.Text == "de");

        Press(window, Key.Escape);
        Assert.False(window.IsVisible);
        Assert.Null(Keyboard.FocusedElement as HotkeyBox);
    });

    /// <summary>The menu opens on the screen itself, so only on a computer where nobody works.</summary>
    [OnGitHubFact]
    public void MenuNearTheClockWorksWithoutMouse() => screen.Run(app =>
    {
        Speech.Choose(LanguageChoice.Russian);
        app.Fill();
        var menu = app.Menu!;
        menu.Toggle(new System.Drawing.Rectangle(600, 600, 16, 16));
        Settle();
        menu.Activate();
        Settle();
        var buttons = Inside<Button>(menu).ToArray();
        Assert.Equal(["Исправить вручную", "Запоминать набранное…", "Настройки", "Выйти"], buttons.Select(Name));
        foreach (var key in new[] { Key.Down, Key.Tab })
        {
            buttons[0].Focus();
            foreach (var next in buttons.Skip(1).Append(buttons[0]))
            {
                Press(menu, key);
                Assert.Same(next, Keyboard.FocusedElement);
                Assert.True(FrameSeen(next), Name(next));
            }
        }
        Press(menu, Key.Escape);
        Assert.False(menu.IsVisible);
        Thread.Sleep(400); // The menu takes a quick second click for the one that has closed it.
        menu.Toggle(new System.Drawing.Rectangle(600, 600, 16, 16));
        Settle();
        menu.Activate();
        buttons[2].Focus();
        Press(menu, Key.Enter);
        Assert.False(menu.IsVisible);
        Assert.True(app.Window.IsVisible);
        app.Window.Close();
    });

    private static MainWindow Open(App app)
    {
        Speech.Choose(LanguageChoice.Russian);
        TranslITMap.Reload();
        var window = Pictures.Aside(app.Window);
        Settle();
        return window;
    }

    private static T Named<T>(DependencyObject root, string name) where T : FrameworkElement => Inside<T>(root).First(at => at.IsVisible && Name(at) == name);

    private static List<string> Around(Window window)
    {
        var bad = new List<string>();
        Settle();
        Keyboard.ClearFocus();
        var wanted = Inside<Control>(window).Where(at => at is ButtonBase or TextBoxBase or ComboBox && at is not RepeatButton && at is { IsVisible: true, IsEnabled: true, Focusable: true, IsTabStop: true }
            && !(at is ToggleButton && at.TemplatedParent is ComboBox)).ToHashSet<object>();
        var seen = new List<FrameworkElement>();
        for (var step = 0; step < 400; step++)
        {
            Press(window, Key.Tab);
            if (Keyboard.FocusedElement is not FrameworkElement at) { bad.Add("focus is nowhere after " + (seen.Count > 0 ? Tell(seen[^1]) : "start")); break; }
            if (seen.Contains(at)) { if (at != seen[0]) bad.Add($"stuck at {Tell(at)}"); break; }
            seen.Add(at);
            if (Name(at) == "") bad.Add($"no name: {Tell(at)}");
            if (!FrameSeen(at)) bad.Add($"no frame: {Tell(at)}");
            if (Cut(at)) bad.Add($"cut: {Tell(at)}");
        }
        bad.AddRange(wanted.Except(seen).Cast<FrameworkElement>().Select(at => "not reached: " + Tell(at)));
        // The way back.
        for (var i = seen.Count - 1; i >= 0 && seen.Count > 1; i--)
        {
            seen[(i + 1) % seen.Count].Focus();
            seen[(i + 1) % seen.Count].MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous));
            if (Keyboard.FocusedElement != seen[i]) bad.Add($"back from {Tell(seen[(i + 1) % seen.Count])}: {Keyboard.FocusedElement}");
        }
        return bad;
    }

    private static string Tell(FrameworkElement at) => $"{at.GetType().Name} «{Name(at)}» {at.Name}";

    private static string Name(FrameworkElement at) => at is ListBoxItem ? AutomationProperties.GetName(at) : UIElementAutomationPeer.CreatePeerForElement(at)?.GetName() ?? "";

    /// <summary>The frame lies over the control, or its own edge has the color of the program.</summary>
    private static bool FrameSeen(FrameworkElement at) =>
        AdornerLayer.GetAdornerLayer(at)?.GetAdorners(at)?.Any(adorner => adorner.GetType().Name == "FocusVisualAdorner") == true
        || at is Control control && control.Template.FindName("Frame", control) is Border { BorderBrush: SolidColorBrush edge } && edge.Color.A > 0
            && new[] { "Accent", "OnAccent" }.Any(name => ((SolidColorBrush)at.FindResource(name)).Color == edge.Color);

    /// <summary>A part of it is behind the edge of a page that scrolls, and so is its frame.</summary>
    private static bool Cut(FrameworkElement at)
    {
        for (var up = VisualTreeHelper.GetParent(at); up != null; up = VisualTreeHelper.GetParent(up))
            if (up is ScrollContentPresenter view)
            {
                var box = at.TransformToAncestor(view).TransformBounds(new Rect(at.RenderSize));
                return box.Left < -.5 || box.Top < -.5 && box.Height <= view.ActualHeight || box.Right > view.ActualWidth + .5 || box.Bottom > view.ActualHeight + .5 && box.Height <= view.ActualHeight;
            }
        return false;
    }
}

/// <summary>Skipped anywhere but on GitHub.</summary>
public sealed class OnGitHubFactAttribute : FactAttribute
{
    public OnGitHubFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") Skip = "Opens a window on the screen: runs on GitHub.";
    }
}
