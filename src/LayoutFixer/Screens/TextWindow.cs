using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using BusyGarden.Wpf;

namespace LayoutFixer.Screens;

/// <summary>Type on the left, read on the right. The cross hides it, and what was typed stays until the program ends.</summary>
internal sealed class TextWindow : BusyGardenWindow
{
    private readonly TextBlock poke = new TextBlock { TextWrapping = TextWrapping.Wrap }.Say(TextBlock.TextProperty, "hand.no-keys");
    private readonly Border bar = new() { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 12) };
    private readonly DispatcherTimer hide = new() { Interval = TimeSpan.FromSeconds(4) };
    private readonly ComboBox target = new() { MinWidth = 150, VerticalAlignment = VerticalAlignment.Center };
    private bool filling;

    internal TextBox Input { get; } = Field("hand.input");
    internal TextBox Output { get; } = Field("hand.output");

    internal TextWindow()
    {
        this.Say(TitleProperty, "menu.by-hand");
        (Width, Height, MinWidth, MinHeight) = (720, 340, 480, 300);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        HideOnClose = true;
        Sign = new FlowerSign { BloomOnHover = true };
        Output.IsReadOnly = true;

        var swap = new Button { Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }.Say(ToolTipProperty, "hand.to-left").Say(AutomationProperties.NameProperty, "hand.to-left");
        BusyGarden.Wpf.Sign.SetIcon(swap, "to-left");
        swap.Click += (_, _) => { Input.Text = Output.Text; Input.SelectAll(); Input.Focus(); };
        var copy = new Button().Say(ContentProperty, "hand.copy");
        BusyGarden.Wpf.Sign.SetIcon(copy, "copy");
        copy.Click += (_, _) => { if (Output.Text != "") Windows32.ClipboardText.Set(Output.Text); };

        target.Say(AutomationProperties.NameProperty, "hand.which-layout");
        target.Items.Add(new ComboBoxItem().Say(ContentProperty, "hand.automatic"));
        Fill();
        target.SelectionChanged += (_, _) =>
        {
            if (filling) return;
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
        var label = new TextBlock { Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }.Say(TextBlock.TextProperty, "hand.to-layout");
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
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible || !IsLoaded) return;
            Fill();
            Correct();
            _ = Dispatcher.InvokeAsync(() => { Input.Focus(); }, DispatcherPriority.Loaded);
        };
    }

    /// <summary>The table of letters may have changed while the window was hidden.</summary>
    private void Fill()
    {
        filling = true;
        while (target.Items.Count > 1) target.Items.RemoveAt(1);
        foreach (var layout in TranslITMap.Layouts) target.Items.Add(layout);
        target.SelectedIndex = TranslITMap.TargetLayout == null ? 0 : Math.Max(0, TranslITMap.Layouts.IndexOf(TranslITMap.TargetLayout) + 1);
        filling = false;
    }

    private void Correct() => Output.Text = TranslITMap.Convert(Input.Text);

    /// <summary>The key combination was pressed right here.</summary>
    internal void Poke()
    {
        bar.Visibility = Visibility.Visible;
        hide.Stop();
        hide.Start();
        Input.Focus();
    }

    private static TextBox Field(string key)
    {
        var field = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalContentAlignment = VerticalAlignment.Top };
        field.SetResourceReference(StyleProperty, "Field");
        return field.Say(AutomationProperties.NameProperty, key);
    }
}
