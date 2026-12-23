using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Shapes;
using Palisadnik.Wpf;
using Palisadnik.Wpf.Pages;

namespace LayoutFixer.Screens;

/// <summary>Settings, the table of letters, updates, messages to the developer and what the program is.</summary>
internal sealed class MainWindow : PalisadnikWindow
{
    private readonly App app;
    private readonly ListBox sections = new();
    private readonly Grid pages = new() { Margin = new Thickness(22, 18, 14, 18) };
    private CheckBox listening = null!;
    private readonly UpdatePage updates = new();
    private readonly ListBoxItem update;
    private readonly Ellipse dot = new() { Width = 8, Height = 8, Margin = new Thickness(8, 0, 0, 0) };

    internal MainWindow(App app)
    {
        this.app = app;
        Title = Speech.Of("Ирис", "Pocket Iris");
        (Width, Height, MinWidth, MinHeight) = (792, 592, 672, 492);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        CanHide = true;
        Sign = new FlowerSign { BloomOnHover = true };

        sections.SetResourceReference(StyleProperty, "SectionList");
        AutomationProperties.SetName(sections, Speech.Of("Разделы", "Sections"));
        sections.SelectionChanged += (_, e) => { if (e.Source == sections) Turn(); };

        var services = app.Services;
        updates.Connect(new UpdateSource(services.App, services.Checker) { Download = services.Download, Install = services.Install });
        updates.Checked += () => { services.Told(); Mark(); };
        var feedback = new FeedbackPage();
        feedback.Connect(services.Feedback, Speech.Of("В журнале время, длина текста и раскладка. Самого текста в нём нет.", "The journal has times, the length of a text and the layout. The text itself is not there."));

        Add("fix", Speech.Of("Исправление", "Correction"), Scroll(Correction()));
        Add("remember", Speech.Of("Набранное", "Typed text"), Scroll(Typed()));
        Add("table", Speech.Of("Таблица букв", "Table of letters"), new TablePage());
        Add("view", Speech.Of("Вид", "Look"), Scroll(Look()));
        update = Add("update", Speech.Of("Обновление", "Update"), updates, dot);
        Add("write", Speech.Of("Написать разработчику", "Write to the developer"), feedback);
        Add("about", Speech.Of("О программе", "About"), About(services));
        dot.SetResourceReference(Shape.FillProperty, "Accent");
        Mark();

        var version = TablePage.Words(Speech.Of($"Версия {UpdatePage.Title(services.App.Version)}", $"Version {UpdatePage.Title(services.App.Version)}"), "NoteText");
        version.Margin = new Thickness(10, 4, 10, 8);
        DockPanel.SetDock(version, Dock.Bottom);
        var side = new DockPanel { Margin = new Thickness(8, 10, 8, 10) };
        side.Children.Add(version);
        side.Children.Add(sections);
        var border = new Border { Width = 200, BorderThickness = new Thickness(0, 0, 1, 0), Child = side };
        border.SetResourceReference(Border.BorderBrushProperty, "Line");
        DockPanel.SetDock(border, Dock.Left);
        var all = new DockPanel();
        all.Children.Add(border);
        all.Children.Add(pages);
        Content = all;
        Section = 0;
    }

    /// <summary>It may be turned on and off in the menu near the clock too.</summary>
    internal void ShowListening() => listening.IsChecked = app.Settings.Listen;

    internal int Count => pages.Children.Count;
    internal int Section { get => sections.SelectedIndex; set => sections.SelectedIndex = value; }

    /// <summary>The program ends: a download stops and goes on next time.</summary>
    internal void Stop() => updates.Stop();

    private ListBoxItem Add(string icon, string name, FrameworkElement page, FrameworkElement? mark = null)
    {
        var row = new DockPanel();
        if (mark != null) { DockPanel.SetDock(mark, Dock.Right); row.Children.Add(mark); }
        row.Children.Add(new TextBlock { Text = name, TextWrapping = TextWrapping.Wrap });
        var item = new ListBoxItem { Content = row };
        Palisadnik.Wpf.Sign.SetIcon(item, icon); // Sign alone is the flower of this window.
        AutomationProperties.SetName(item, name);
        sections.Items.Add(item);
        page.Visibility = Visibility.Collapsed;
        if (page is UserControl) page.Margin = new Thickness(0, 0, 8, 0);
        pages.Children.Add(page);
        return item;
    }

    private void Turn()
    {
        for (var i = 0; i < pages.Children.Count; i++) pages.Children[i].Visibility = i == Section ? Visibility.Visible : Visibility.Collapsed;
        if (pages.Children[Section] == updates && !app.Demo) updates.Begin();
    }

    private void Mark()
    {
        dot.Visibility = app.Services.HasUpdate ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(update, app.Services.HasUpdate ? Speech.Of("Обновление, есть новая версия", "Update, there is a new version") : Speech.Of("Обновление", "Update"));
    }

    private static ScrollViewer Scroll(UIElement content) => new() { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

    private StackPanel Correction()
    {
        var settings = app.Settings;
        var panel = Page();
        Head(Speech.Of("Сочетание клавиш", "Key combination"));
        Note(Speech.Of("Выделите текст и нажмите сочетание. Скопированный текст тоже исправится, если вы согласитесь.", "Select a text and press the combination. A copied text is corrected too, if you agree."));
        var keys = new HotkeyBox(app);
        panel.Children.Add(keys);
        var taken = Bar(Speech.Of("Это сочетание занято другой программой. Возможно, ещё работает прежний LayoutFixer: закройте его или выберите другое сочетание.", "Another program has this combination. Maybe the old LayoutFixer still runs: close it or choose another combination."));
        void Taken()
        {
            taken.Visibility = app.Demo || app.Keys.Registered ? Visibility.Collapsed : Visibility.Visible;
            app.Fill();
        }
        keys.Chosen += Taken;
        taken.Visibility = app.Demo || app.Keys.Registered ? Visibility.Collapsed : Visibility.Visible;

        Head(Speech.Of("Работа", "Work"));
        Check(Speech.Of("Показывать исправленное слово рядом с текстом", "Show the corrected word near the text"), settings.ShowHint, on => settings.ShowHint = on);
        var start = Check(Speech.Of("Запускать вместе с Windows", "Start with Windows"), !app.Demo && StartupRegistration.IsEnabled(), null);
        var changing = false;
        void Start()
        {
            if (changing || app.Demo) return;
            changing = true;
            if (!StartupRegistration.SetEnabled(start.IsChecked == true)) start.IsChecked = StartupRegistration.IsEnabled();
            changing = false;
        }
        start.Checked += (_, _) => Start();
        start.Unchecked += (_, _) => Start();
        Activated += (_, _) => { if (app.Demo) return; changing = true; start.IsChecked = StartupRegistration.IsEnabled(); changing = false; };
        Old();
        return panel;

        void Head(string text) => MainWindow.Head(panel, text);
        void Note(string text) => MainWindow.Note(panel, text);
        CheckBox Check(string text, bool on, Action<bool>? change) => MainWindow.Check(panel, settings, text, on, change);

        Border Bar(string text)
        {
            var bar = new Border { Child = TablePage.Words(text, "BodyText"), Margin = new Thickness(0, 8, 0, 0) };
            bar.SetResourceReference(StyleProperty, "WarningBar");
            panel.Children.Add(bar);
            return bar;
        }

        // Up to version 0.6 the journal held every corrected text. The file belongs to the user, so only on request.
        void Old()
        {
            var file = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "layoutfixer.log");
            if (app.Demo || !File.Exists(file)) return;
            var row = new StackPanel();
            row.Children.Add(TablePage.Words(Speech.Of($"Прежний LayoutFixer записывал все исправленные тексты в файл {file}. Новая версия текстов не хранит.", $"The old LayoutFixer wrote every corrected text to {file}. The new version keeps no texts."), "BodyText"));
            var bar = new Border { Child = row, Margin = new Thickness(0, 8, 0, 0) };
            bar.SetResourceReference(StyleProperty, "MessageBar");
            var delete = TablePage.Button(Speech.Of("Удалить старый журнал", "Delete the old journal"), () =>
            {
                try { File.Delete(file); bar.Visibility = Visibility.Collapsed; }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { app.Services.Log("delete_old_journal", error); }
            });
            (delete.Margin, delete.HorizontalAlignment) = (new Thickness(0, 8, 0, 0), HorizontalAlignment.Left);
            row.Children.Add(delete);
            panel.Children.Add(bar);
        }
    }

    private StackPanel Typed()
    {
        var settings = app.Settings;
        var panel = Page();
        listening = Check(Speech.Of("Запоминать набранное и исправлять его без выделения", "Remember what I type and correct it without selecting"), settings.Listen, on => { if (settings.Listen != on) app.Listen(on); });
        Note(App.AboutListening(settings.ListenLength));
        var about = (TextBlock)panel.Children[^1];
        about.Margin = new Thickness(28, 0, 0, 2);
        Head(Speech.Of("Сколько помнить", "How much to remember"));
        Choices("Lengths", [.. AppSettings.ListenLengths.Select(length => (length, Speech.Of($"{length} знаков", $"{length} letters")))], settings.ListenLength, length =>
        {
            settings.ListenLength = length;
            about.Text = App.AboutListening(length);
            app.Listen();
            app.Fill();
        });
        return panel;

        void Head(string text) => MainWindow.Head(panel, text);
        void Note(string text) => MainWindow.Note(panel, text);
        CheckBox Check(string text, bool on, Action<bool>? change) => MainWindow.Check(panel, settings, text, on, change);
        void Choices<T>(string group, (T Value, string Name)[] all, T now, Action<T> choose) where T : struct => MainWindow.Choices(panel, settings, group, all, now, choose);
    }

    private StackPanel Look()
    {
        var settings = app.Settings;
        var panel = Page();
        Head(Speech.Of("Тема и цвета", "Theme and colors"));
        Choices("Themes", [(ThemeChoice.System, Speech.Of("Как в Windows", "As in Windows")), (ThemeChoice.Light, Speech.Of("Светлый", "Light")), (ThemeChoice.Dark, Speech.Of("Тёмный", "Dark"))],
            app.Theme.Choice, choice => { settings.Theme = choice.ToString(); app.Theme.Choose(choice); });
        var colors = new PairPicker { Margin = new Thickness(0, 6, 0, 0) };
        colors.Chosen += id => { settings.Pair = id; settings.Save(); };
        panel.Children.Add(colors);

        Head(Speech.Of("Язык", "Language"));
        Choices("Languages", [(LanguageChoice.System, Speech.Of("Как в Windows", "As in Windows")), (LanguageChoice.Russian, "Русский"), (LanguageChoice.English, "English")],
            Speech.Choice, choice => { settings.Language = choice.ToString(); Dispatcher.BeginInvoke(() => app.Retell(choice)); });
        Head(Speech.Of("Движение", "Motion"));
        Check(Speech.Of("Анимация", "Animation"), settings.Animation, on => Animations.User = settings.Animation = on);
        return panel;

        void Head(string text) => MainWindow.Head(panel, text);
        CheckBox Check(string text, bool on, Action<bool>? change) => MainWindow.Check(panel, settings, text, on, change);
        void Choices<T>(string group, (T Value, string Name)[] all, T now, Action<T> choose) where T : struct => MainWindow.Choices(panel, settings, group, all, now, choose);
    }

    private static StackPanel Page() => new() { Margin = new Thickness(0, 0, 8, 0) };

    private static void Head(Panel panel, string text)
    {
        var head = TablePage.Words(text, "SectionText");
        head.Margin = new Thickness(0, panel.Children.Count == 0 ? 0 : 20, 0, 4);
        panel.Children.Add(head);
    }

    private static void Note(Panel panel, string text)
    {
        var note = TablePage.Words(text, "NoteText");
        note.Margin = new Thickness(0, 0, 0, 8);
        panel.Children.Add(note);
    }

    private static CheckBox Check(Panel panel, AppSettings settings, string text, bool on, Action<bool>? change)
    {
        var check = new CheckBox { Content = text, IsChecked = on, Margin = new Thickness(0, 4, 0, 4) };
        if (change != null)
        {
            check.Checked += (_, _) => { change(true); settings.Save(); };
            check.Unchecked += (_, _) => { change(false); settings.Save(); };
        }
        panel.Children.Add(check);
        return check;
    }

    private static void Choices<T>(Panel panel, AppSettings settings, string group, (T Value, string Name)[] all, T now, Action<T> choose) where T : struct
    {
        var row = new WrapPanel();
        foreach (var (value, name) in all)
        {
            var button = new RadioButton { GroupName = group, Content = name, IsChecked = value.Equals(now), Margin = new Thickness(0, 0, 6, 0) };
            button.SetResourceReference(StyleProperty, "PaletteChoice");
            AutomationProperties.SetName(button, name);
            button.Checked += (_, _) => { choose(value); settings.Save(); };
            row.Children.Add(button);
        }
        panel.Children.Add(row);
    }

    private static AboutPage About(Services services)
    {
        var page = new AboutPage();
        var name = Speech.Of("Ирис", "Iris");
        page.Connect(new AboutInfo(name, Speech.Of("Исправляет раскладку: «ghbdtn» становится «привет».", "Fixes the keyboard layout: “ghbdtn” becomes “привет”."), services.App.Version,
            Speech.Of(
                "В греческих мифах Ирида – богиня радуги и вестница богов, она переносила слова между небом и землёй. По-гречески iris – и радуга, и цветок. Программа тоже переносит слова между двумя мирами, только это раскладки. Её герой – жёлтая серединка цветка: она превращается в текстовый курсор, проходит по слову и исправляет его.",
                "In Greek myths Iris is the goddess of the rainbow and the messenger of the gods, she carried words between heaven and earth. In Greek iris is both the rainbow and the flower. The program carries words between two worlds too, only these are keyboard layouts. Its hero is the yellow heart of the flower: it becomes a text cursor, passes along the word and corrects it."))
        {
            Links = [(Speech.Of("Исходный код", "Source code"), new Uri("https://github.com/" + services.App.Repo)), (Speech.Of("Палисадник", "Pocket Garden"), new Uri("https://github.com/IavnFGV/palisadnik"))],
        }, new FlowerSign { BloomOnHover = true });
        return page;
    }
}
