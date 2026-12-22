using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Palisadnik.Wpf;

namespace LayoutFixer.Screens;

/// <summary>Which letter stands on the same key in every layout.</summary>
internal sealed class TablePage : DockPanel
{
    private readonly StackPanel rows = new();
    private readonly TextBlock said = Words("", "NoteText");
    private readonly StackPanel question = new() { Orientation = Orientation.Horizontal, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBox newLayout = new() { Width = 70, MaxLength = 12 };
    private List<string> layouts = [];

    internal TablePage()
    {
        var head = new StackPanel();
        head.Children.Add(Words(Speech.Of("Таблица букв", "Table of letters"), "PageText"));
        var about = Words(Speech.Of("В строке буквы одной клавиши в разных раскладках. По этой таблице Ирис исправляет текст.", "A row holds the letters of one key in different layouts. Pocket Iris corrects a text by this table."), "NoteText");
        about.Margin = new Thickness(0, 4, 0, 10);
        head.Children.Add(about);
        SetDock(head, Dock.Top);

        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(Button(Speech.Of("Сохранить", "Save"), Save, "Primary"));
        buttons.Children.Add(Button(Speech.Of("Добавить строку", "Add a row"), () => { AddRow([]); Scroll(); }));
        buttons.Children.Add(Button(Speech.Of("Вернуть исходную", "Restore the original"), () => question.Visibility = Visibility.Visible));
        newLayout.SetResourceReference(StyleProperty, "Field");
        AutomationProperties.SetName(newLayout, Speech.Of("Имя новой раскладки, например de", "Name of a new layout, for example de"));
        newLayout.ToolTip = AutomationProperties.GetName(newLayout);
        newLayout.Margin = new Thickness(0, 0, 6, 6);
        // The field and its button go to the next line only together.
        var layout = new StackPanel { Orientation = Orientation.Horizontal };
        var label = Words(Speech.Of("Новая раскладка", "New layout"), "BodyText");
        (label.VerticalAlignment, label.Margin) = (VerticalAlignment.Center, new Thickness(0, 0, 8, 6));
        foreach (var part in new UIElement[] { label, newLayout, Button(Speech.Of("Добавить", "Add"), AddLayout) }) layout.Children.Add(part);
        buttons.Children.Add(layout);

        var ask = Words(Speech.Of("Ваши изменения в таблице пропадут.", "Your changes in the table will be lost."), "BodyText");
        ask.VerticalAlignment = VerticalAlignment.Center;
        ask.Margin = new Thickness(0, 0, 10, 0);
        question.Children.Add(ask);
        question.Children.Add(Button(Speech.Of("Вернуть", "Restore"), () =>
        {
            question.Visibility = Visibility.Collapsed;
            TranslITMap.ResetToDefaultInMemory();
            var kept = Keep();
            Read();
            said.Text = Told(kept);
        }));
        question.Children.Add(Button(Speech.Of("Оставить", "Keep mine"), () => question.Visibility = Visibility.Collapsed));

        var foot = new StackPanel();
        foreach (var part in new UIElement[] { buttons, question, said }) foot.Children.Add(part);
        SetDock(foot, Dock.Bottom);
        Children.Add(head);
        Children.Add(foot);
        Children.Add(new ScrollViewer { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        Read();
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
            var name = Words(layout, "SectionText");
            (name.Width, name.TextAlignment, name.Margin) = (64, TextAlignment.Center, new Thickness(0, 0, 6, 4));
            head.Children.Add(name);
        }
        rows.Children.Add(head);
        foreach (var row in map.ToArray()) AddRow(row);
    }

    private void AddRow(string[] letters)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        for (var i = 0; i < layouts.Count; i++)
        {
            var cell = new TextBox { Text = i < letters.Length ? letters[i] : "", Width = 64, MaxLength = 4, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
            cell.SetResourceReference(StyleProperty, "Field");
            AutomationProperties.SetName(cell, layouts[i]);
            row.Children.Add(cell);
        }
        var delete = new Button();
        Sign.SetIcon(delete, "delete");
        delete.SetResourceReference(StyleProperty, "Quiet");
        delete.Click += (_, _) => rows.Children.Remove(row);
        row.Children.Add(delete);
        rows.Children.Add(row);
    }

    private List<string[]> Letters() => [.. rows.Children.OfType<StackPanel>().Skip(1)
        .Select(row => row.Children.OfType<TextBox>().Select(cell => cell.Text).ToArray()).Where(row => row.Any(letter => letter != ""))];

    private void AddLayout()
    {
        var name = newLayout.Text.Trim();
        if (name == "" || layouts.Contains(name))
        {
            said.Text = name == "" ? Speech.Of("Напишите имя раскладки, например de.", "Type the name of a layout, for example de.") : Speech.Of("Такая раскладка уже есть.", "There is such a layout already.");
            return;
        }
        Show([.. layouts, name], Letters());
        (newLayout.Text, said.Text) = ("", "");
    }

    private void Save()
    {
        (TranslITMap.Layouts, TranslITMap.Map) = ([.. layouts], Letters());
        said.Text = Told(Keep());
    }

    private static string Told(bool kept) => kept ? Speech.Of("Сохранено.", "Saved.") : Speech.Of("Не удалось записать таблицу на диск.", "Could not write the table to the disk.");

    private void Scroll() => (rows.Parent as ScrollViewer)?.ScrollToEnd();

    internal static TextBlock Words(string text, string style)
    {
        var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        block.SetResourceReference(StyleProperty, style);
        return block;
    }

    internal static Button Button(string text, Action click, string? style = null)
    {
        var button = new Button { Content = text, Margin = new Thickness(0, 0, 6, 6) };
        if (style != null) button.SetResourceReference(StyleProperty, style);
        button.Click += (_, _) => click();
        return button;
    }
}
