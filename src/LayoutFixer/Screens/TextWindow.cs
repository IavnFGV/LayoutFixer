using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Palisadnik.Wpf;

namespace LayoutFixer.Screens;

/// <summary>Type on the left, read on the right.</summary>
internal sealed class TextWindow : PalisadnikWindow
{
    private readonly TextBlock poke = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Border bar = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 12) };
    private readonly DispatcherTimer hide = new() { Interval = TimeSpan.FromSeconds(4) };

    internal TextBox Input { get; } = Field(Speech.Of("Исходный текст", "Your text"));
    internal TextBox Output { get; } = Field(Speech.Of("Исправленный текст", "Corrected text"));

    internal TextWindow()
    {
        Title = Speech.Of("Исправить вручную", "Correct by hand");
        (Width, Height, MinWidth, MinHeight) = (720, 340, 480, 300);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Sign = new FlowerSign { BloomOnHover = true };
        Output.IsReadOnly = true;

        var swap = new Button { Content = "⇄", Width = 40, Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = Speech.Of("Перенести результат налево", "Move the result to the left") };
        AutomationProperties.SetName(swap, (string)swap.ToolTip);
        swap.Click += (_, _) => { Input.Text = Output.Text; Input.SelectAll(); Input.Focus(); };
        var copy = new Button { Content = Speech.Of("Копировать", "Copy") };
        Palisadnik.Wpf.Sign.SetIcon(copy, "copy");
        copy.Click += (_, _) => { if (Output.Text != "") Windows32.ClipboardText.Set(Output.Text); };

        var target = new ComboBox { MinWidth = 150, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(target, Speech.Of("В какую раскладку", "To which layout"));
        target.Items.Add(Speech.Of("Сама определит", "Automatic"));
        foreach (var layout in TranslITMap.Layouts) target.Items.Add(layout);
        target.SelectedIndex = TranslITMap.TargetLayout == null ? 0 : Math.Max(0, TranslITMap.Layouts.IndexOf(TranslITMap.TargetLayout) + 1);
        target.SelectionChanged += (_, _) =>
        {
            TranslITMap.TargetLayout = target.SelectedIndex <= 0 ? null : (string)target.SelectedItem;
            TablePage.Keep();
            Correct();
        };
        Input.TextChanged += (_, _) => Correct();
        hide.Tick += (_, _) => { hide.Stop(); bar.Visibility = Visibility.Collapsed; };

        var fields = new Grid();
        foreach (var width in new[] { new GridLength(1, GridUnitType.Star), GridLength.Auto, new GridLength(1, GridUnitType.Star) }) fields.ColumnDefinitions.Add(new() { Width = width });
        Grid.SetColumn(swap, 1);
        Grid.SetColumn(Output, 2);
        foreach (var part in new UIElement[] { Input, swap, Output }) fields.Children.Add(part);

        var below = new DockPanel { Margin = new Thickness(0, 12, 0, 0), LastChildFill = false };
        var label = new TextBlock { Text = Speech.Of("В раскладку", "To layout"), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        label.SetResourceReference(StyleProperty, "BodyText");
        DockPanel.SetDock(copy, Dock.Right);
        foreach (var part in new UIElement[] { copy, label, target }) below.Children.Add(part);

        bar.SetResourceReference(StyleProperty, "MessageBar");
        bar.Child = poke;
        var all = new DockPanel { Margin = new Thickness(18, 14, 18, 18) };
        DockPanel.SetDock(bar, Dock.Top);
        DockPanel.SetDock(below, Dock.Bottom);
        foreach (var part in new UIElement[] { bar, below, fields }) all.Children.Add(part);
        Content = all;
        Loaded += (_, _) => Input.Focus();
    }

    private void Correct() => Output.Text = TranslITMap.Convert(Input.Text);

    /// <summary>The key combination was pressed right here.</summary>
    internal void Poke()
    {
        poke.Text = Speech.Of("Здесь ничего нажимать не нужно: пишите слева, справа сразу будет исправленный текст.", "No need to press anything here: type on the left, the corrected text is on the right at once.");
        bar.Visibility = Visibility.Visible;
        hide.Stop();
        hide.Start();
        Input.Focus();
    }

    private static TextBox Field(string name)
    {
        var field = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalContentAlignment = VerticalAlignment.Top };
        field.SetResourceReference(StyleProperty, "Field");
        AutomationProperties.SetName(field, name);
        return field;
    }
}
