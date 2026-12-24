using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using BusyGarden.Wpf;

namespace LayoutFixer.Screens;

/// <summary>Which letter stands on the same key in every layout.</summary>
internal sealed class TablePage : DockPanel
{
    private readonly StackPanel rows = new();
    private readonly TextBlock said = Words(null, "NoteText");
    private readonly TextBox newLayout = new() { Width = 70, MaxLength = 12 };
    private readonly TextBlock spoiled = Words(null, "BodyText");
    private readonly Border warning = new() { Margin = new Thickness(0, 0, 0, 10) };
    private List<string> layouts = [];

    internal TablePage()
    {
        var head = new StackPanel();
        head.Children.Add(Words("sections.table", "PageText"));
        var about = Words("table.about", "NoteText");
        about.Margin = new Thickness(0, 4, 0, 10);
        head.Children.Add(about);
        warning.Child = spoiled;
        warning.SetResourceReference(StyleProperty, "WarningBar");
        head.Children.Add(warning);
        SetDock(head, Dock.Top);

        var restore = Button("table.restore");
        var question = Ask(restore, Words("table.lost", "BodyText"), "table.restore", "table.keep", () =>
        {
            TranslITMap.ResetToDefaultInMemory();
            var kept = Keep();
            Read();
            Tell(kept);
        });
        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(Button("table.save", Save, "Primary"));
        buttons.Children.Add(Button("table.add-row", () => { AddRow([]).Children[0].Focus(); Scroll(); }));
        buttons.Children.Add(restore);
        newLayout.SetResourceReference(StyleProperty, "Field");
        newLayout.Say(AutomationProperties.NameProperty, "table.new-layout-name").Say(ToolTipProperty, "table.new-layout-name");
        newLayout.Margin = new Thickness(0, 0, 6, 6);
        newLayout.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; AddLayout(); } };
        // The field and its button go to the next line only together.
        var layout = new StackPanel { Orientation = Orientation.Horizontal };
        var label = Words("table.new-layout", "BodyText");
        (label.VerticalAlignment, label.Margin) = (VerticalAlignment.Center, new Thickness(0, 0, 8, 6));
        foreach (var part in new UIElement[] { label, newLayout, Button("table.add-layout", AddLayout) }) layout.Children.Add(part);
        buttons.Children.Add(layout);

        var foot = new StackPanel();
        foreach (var part in new UIElement[] { buttons, question, said }) foot.Children.Add(part);
        SetDock(foot, Dock.Bottom);
        Children.Add(head);
        Children.Add(foot);
        Children.Add(new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        Read();
        Refresh();
    }

    /// <summary>Tells about a spoiled table until another one is saved.</summary>
    internal void Refresh()
    {
        var file = TranslITMap.SpoiledFilePath;
        warning.Visibility = file == null ? Visibility.Collapsed : Visibility.Visible;
        spoiled.Text = file == null ? "" : Speech.Text("table.spoiled", file);
    }

    /// <returns>False when the disk did not take the table.</returns>
    internal static bool Keep()
    {
        try
        {
            Directory.CreateDirectory(AppFolder.Path);
            TranslITMap.Save();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return false; }
    }

    private void Read() => Show([.. TranslITMap.Layouts], TranslITMap.Map);

    private void Show(List<string> names, IEnumerable<string[]> map)
    {
        layouts = names;
        rows.Children.Clear();
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var layout in layouts)
        {
            var name = Words(null, "SectionText");
            (name.Text, name.Width, name.TextAlignment, name.Margin) = (layout, 64, TextAlignment.Center, new Thickness(0, 0, 6, 4));
            head.Children.Add(name);
        }
        rows.Children.Add(head);
        foreach (var row in map.ToArray()) AddRow(row);
    }

    private StackPanel AddRow(string[] letters)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        for (var i = 0; i < layouts.Count; i++)
        {
            var cell = new TextBox { Text = i < letters.Length ? letters[i] : "", Width = 64, MaxLength = 4, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            cell.SetResourceReference(StyleProperty, "Field");
            AutomationProperties.SetName(cell, layouts[i]);
            row.Children.Add(cell);
        }
        var delete = new Button().Say(ToolTipProperty, "table.delete-row").Say(AutomationProperties.NameProperty, "table.delete-row");
        Sign.SetIcon(delete, "delete");
        delete.SetResourceReference(StyleProperty, "Quiet");
        delete.Click += (_, _) =>
        {
            // The keyboard goes to the row that takes this place, or to the last one.
            var at = rows.Children.IndexOf(row);
            rows.Children.Remove(row);
            var next = (StackPanel)rows.Children[Math.Min(at, rows.Children.Count - 1)];
            next.Children.OfType<Button>().FirstOrDefault()?.Focus();
        };
        row.Children.Add(delete);
        rows.Children.Add(row);
        return row;
    }

    private List<string[]> Letters() => [.. rows.Children.OfType<StackPanel>().Skip(1)
        .Select(row => row.Children.OfType<TextBox>().Select(cell => cell.Text).ToArray()).Where(row => row.Any(letter => letter != ""))];

    private void AddLayout()
    {
        var name = newLayout.Text.Trim();
        if (name == "" || layouts.Contains(name))
        {
            said.Say(TextBlock.TextProperty, name == "" ? "table.name-needed" : "table.name-taken");
            return;
        }
        Show([.. layouts, name], Letters());
        (newLayout.Text, said.Text) = ("", "");
    }

    private void Save()
    {
        (TranslITMap.Layouts, TranslITMap.Map) = ([.. layouts], Letters());
        Tell(Keep());
    }

    private void Tell(bool kept)
    {
        said.Say(TextBlock.TextProperty, kept ? "table.saved" : "table.not-saved");
        Refresh();
    }

    private void Scroll() => (rows.Parent as ScrollViewer)?.ScrollToEnd();

    /// <param name="key">Null when the text comes later.</param>
    internal static TextBlock Words(string? key, string style)
    {
        var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
        if (key != null) block.Say(TextBlock.TextProperty, key);
        block.SetResourceReference(StyleProperty, style);
        return block;
    }

    /// <summary>One question before something is lost. It opens under the button; the keyboard goes to the answer that changes nothing.</summary>
    internal static StackPanel Ask(Button asks, TextBlock question, string yes, string no, Action agreed)
    {
        var answers = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        var panel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 8, 0, 0) };
        void Answered()
        {
            asks.Focus();
            panel.Visibility = Visibility.Collapsed;
        }
        var keep = Button(no, Answered);
        panel.KeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Answered(); } }; // The question first, the window with the next Esc.
        answers.Children.Add(Button(yes, () => { Answered(); agreed(); }));
        answers.Children.Add(keep);
        panel.Children.Add(question);
        panel.Children.Add(answers);
        asks.Click += (_, _) =>
        {
            panel.Visibility = Visibility.Visible;
            panel.UpdateLayout();
            panel.BringIntoView();
            keep.Focus();
        };
        return panel;
    }

    internal static Button Button(string key, Action? click = null, string? style = null)
    {
        var button = new Button { Margin = new Thickness(0, 0, 6, 6) }.Say(ContentControl.ContentProperty, key);
        if (style != null) button.SetResourceReference(StyleProperty, style);
        if (click != null) button.Click += (_, _) => click();
        return button;
    }
}
