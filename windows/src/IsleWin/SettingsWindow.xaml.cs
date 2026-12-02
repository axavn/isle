#pragma warning disable WPF0001 // ThemeMode (WPF's Windows 11 look) is still marked experimental
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using IsleWin.Claude;
using IsleWin.Core;
using IsleWin.Media;

namespace IsleWin;

/// Isle's Settings window (SettingsView.swift): 720 × 500, a fixed 185 pt sidebar, and a page of grouped rows. The
/// pages are his, in his order, for what the port has so far: General and Appearance, then under Features Claude
/// Code, Music and Pomodoro. Shortcuts, Calendar and Updates come with those features. Rows keep his titles,
/// captions and ranges; the controls are Windows' own (WPF's Windows 11 theme), as his are macOS's.
///
/// The live preview is his `SettingsPreview`: a change the open island shows, made here while this window is in
/// front, opens the island on the face it's about and holds it there until the pointer has been and gone, or this
/// window closes or loses the focus.
public partial class SettingsWindow : Window
{
    enum SettingsPage { General, Appearance, Claude, Music, Pomodoro }

    readonly IslandWindow _island;
    SettingsPage _page = SettingsPage.General;
    string? _hookMessage;
    int _group;

    static IsleSettings S => IsleSettings.Current;

    public SettingsWindow(IslandWindow island)
    {
        _island = island;
        InitializeComponent();
        ThemeMode = ThemeMode.System;
        BuildSidebar();
        Sidebar.SelectionChanged += (_, _) =>
        {
            if (Sidebar.SelectedItem is ListBoxItem { Tag: SettingsPage p }) ShowPage(p);
        };
        // back in front: the hook and the placement may have changed outside (his `accessRefresh`)
        Activated += (_, _) => { if (Outside() != _outside) ShowPage(_page); };
        Deactivated += (_, _) => _island.EndPreview();
        Closed += (_, _) => _island.EndPreview();
        Select(SettingsPage.General);
    }

    // ---------------- the sidebar ----------------

    static string PageTitle(SettingsPage p) => p switch
    {
        SettingsPage.Claude => "Claude Code",
        _ => p.ToString(),
    };

    /// His SF Symbols (gearshape, paintbrush, sparkles, music.note, timer), as Windows' icon font has them; the
    /// sparkle is drawn, the font has none.
    static UIElement Symbol(SettingsPage p)
    {
        if (p == SettingsPage.Claude)
        {
            var path = new Path
            {
                Data = Geometry.Parse("M12,2 C12.7,8 16,11.3 22,12 C16,12.7 12.7,16 12,22 C11.3,16 8,12.7 2,12 C8,11.3 11.3,8 12,2 Z"),
                Width = 16, Height = 16, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center,
            };
            path.SetResourceReference(Shape.FillProperty, "TextFillColorPrimaryBrush");
            return path;
        }
        string glyph = p switch
        {
            SettingsPage.General => "",
            SettingsPage.Appearance => "",
            SettingsPage.Music => "",
            _ => "",
        };
        return new TextBlock { Text = glyph, FontFamily = IsleStyle.Icons, FontSize = 16, VerticalAlignment = VerticalAlignment.Center };
    }

    void BuildSidebar()
    {
        void Item(SettingsPage p)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Symbol(p));
            row.Children.Add(new TextBlock { Text = PageTitle(p), Margin = new Thickness(12, 0, 0, 0), FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            var item = new ListBoxItem { Content = row, Tag = p };
            System.Windows.Automation.AutomationProperties.SetName(item, PageTitle(p));
            Sidebar.Items.Add(item);
        }
        Item(SettingsPage.General);
        Item(SettingsPage.Appearance);
        var header = Label("Features", 12, "TextFillColorSecondaryBrush");
        header.Margin = new Thickness(0, 10, 0, 0);
        Sidebar.Items.Add(new ListBoxItem { Content = header, IsEnabled = false, Focusable = false });
        Item(SettingsPage.Claude);
        Item(SettingsPage.Music);
        Item(SettingsPage.Pomodoro);
    }

    void Select(SettingsPage p)
    {
        foreach (var o in Sidebar.Items)
            if (o is ListBoxItem { Tag: SettingsPage q } i && q == p) { Sidebar.SelectedItem = i; return; }
    }

    // ---------------- pages ----------------

    /// What the pages show that can change outside this window: the hook (a Claude Code update, another install)
    /// and the island's placement (dragged).
    string Outside() => $"{HookInstaller.IsInstalled(IslePaths.Default)}|{_island.Placement}";
    string _outside = "";

    void ShowPage(SettingsPage p)
    {
        _outside = Outside();
        bool same = p == _page;
        double scroll = Scroller.VerticalOffset;
        _page = p;
        Page.Children.Clear();
        var title = Label(PageTitle(p), 20, "TextFillColorPrimaryBrush");
        title.FontWeight = FontWeights.SemiBold;
        title.Margin = new Thickness(2, 4, 0, 4);
        Page.Children.Add(title);
        switch (p)
        {
            case SettingsPage.General: General(); break;
            case SettingsPage.Appearance: Appearance(); break;
            case SettingsPage.Claude: ClaudeCode(); break;
            case SettingsPage.Music: Music(); break;
            case SettingsPage.Pomodoro: Pomodoro(); break;
        }
        if (same) Scroller.ScrollToVerticalOffset(scroll); else Scroller.ScrollToTop();
    }

    /// General: his page is the island (what Isle shows, which displays, haptics) and the battery, none of which the
    /// port has. Windows has a placement his doesn't: the top of the screen or the taskbar.
    void General()
    {
        string where = _island.Placement;
        string caption = where switch
        {
            "taskbar" => "In the taskbar, opening out of it.",
            "floating" => "Floating where you left it. Drag it to the top of the screen to dock it.",
            _ => "At the top of the screen. Drag it down to float it anywhere.",
        };
        Section("Island", Row("Position", caption, Segmented(
            new[] { ("top", "Top of screen"), ("taskbar", "Taskbar") }, where,
            v => { if (v == "taskbar") _island.PlaceOnTaskbar(); else _island.PlaceAtTop(); ShowPage(_page); })));
    }

    void Appearance()
    {
        var bg = S.Background;
        string caption = bg != PanelBackground.Black && !IslandLook.TransparencyOn()
            ? "Transparency effects are off in Windows Settings, so the island stays black."
            : PanelBackgrounds.Subtitle(bg);
        var rows = new List<FrameworkElement>
        {
            Row("Background", caption, Segmented(
                Enum.GetValues<PanelBackground>().Select(b => (PanelBackgrounds.Key(b), PanelBackgrounds.Title(b))).ToArray(),
                PanelBackgrounds.Key(bg),
                v => { S.PanelBackground = v; Changed(null); ShowPage(_page); })),
        };
        // only Glass has anything to glow into; Prism is already black over the camera
        if (bg == PanelBackground.Glass)
            rows.Add(SwitchRow("Glow from the notch",
                "Black fades from the camera into the open panel. No display attached has a notch.",
                S.PanelNotchGlow, v => { S.PanelNotchGlow = v; Changed(null); }));
        Section("Island", rows.ToArray());
    }

    void ClaudeCode()
    {
        bool installed = HookInstaller.IsInstalled(IslePaths.Default);
        var button = new Button { Content = installed ? "Remove" : "Install" };
        if (installed) button.SetResourceReference(ForegroundProperty, "SystemFillColorCriticalBrush");
        else button.SetResourceReference(StyleProperty, "AccentButtonStyle");
        button.Click += (_, _) =>
        {
            try
            {
                if (installed)
                {
                    HookInstaller.Uninstall(IslePaths.Default);
                    _hookMessage = "Removed. Your other Claude Code hooks were left alone.";
                }
                else
                {
                    HookInstaller.Install(IslePaths.Default, AppContext.BaseDirectory);
                    _hookMessage = "Installed to ~/.isle/bin and added to ~/.claude/settings.json.";
                }
            }
            catch (Exception e) { App.Log(e); _hookMessage = e.Message; }
            ShowPage(_page);
        };
        var icon = IsleStyle.Glyph(installed ? IsleStyle.CheckCircle : IsleStyle.ExclaimCircle, 16, Brushes.Transparent);
        icon.SetResourceReference(TextBlock.ForegroundProperty, installed ? "SystemFillColorSuccessBrush" : "SystemFillColorCautionBrush");
        Section(null, Row(installed ? "Hook installed" : "Hook not installed",
            _hookMessage ?? (installed ? "Claude Code reports to Isle through it." : "Isle sees no sessions until it’s installed."),
            button, icon));

        Section("Sounds",
            SoundRow("Alerts", "Approvals, questions and errors.",
                () => S.Sounds.ClaudeAlertEnabled, v => S.Sounds.ClaudeAlertEnabled = v,
                () => S.Sounds.ClaudeAlert, v => S.Sounds.ClaudeAlert = v),
            SoundRow("Turn finished", null,
                () => S.Sounds.ClaudeDoneEnabled, v => S.Sounds.ClaudeDoneEnabled = v,
                () => S.Sounds.ClaudeDone, v => S.Sounds.ClaudeDone = v));
    }

    /// Music: his page is the waveform's source and the scrubber and shuffle switches, which the port doesn't have
    /// as settings. Windows has Spotify on other devices, signed in here.
    void Music()
    {
        var box = new Border { Padding = new Thickness(16, 12, 16, 14), Child = new SpotifyConnectPanel(_island.Media.Web) };
        Section("Spotify on other devices", box);
    }

    /// Opt-in, and only from here: the interval controls appear once it's on.
    void Pomodoro()
    {
        var p = S.Pomodoro;
        Section(null, SwitchRow("Pomodoro timer",
            "A focus timer in the open panel; while it runs, the time left sits in the island.",
            p.Enabled, v => { p.Enabled = v; Changed(IslandFace.Pomodoro); ShowPage(_page); }));
        if (!p.Enabled) return;
        Section("Intervals", new[]
        {
            StepperRow("Focus", () => p.FocusMinutes, v => p.FocusMinutes = v, 1, 90, "min"),
            StepperRow("Short break", () => p.ShortBreakMinutes, v => p.ShortBreakMinutes = v, 1, 30, "min"),
            StepperRow("Long break", () => p.LongBreakMinutes, v => p.LongBreakMinutes = v, 1, 60, "min"),
            StepperRow("Focus sessions before a long break", () => p.SessionsPerCycle, v => p.SessionsPerCycle = v, 1, 8, ""),
            SoundRow("Sound when an interval ends", null,
                () => p.SoundEnabled, v => p.SoundEnabled = v, () => p.Sound, v => p.Sound = v, preview: false),
        }, "New lengths apply from the next interval.");
    }

    // ---------------- saving, and the preview ----------------

    /// Save; then, once the island has taken the change, show it there (his SettingsPreviewPlan: only while this
    /// window is in front, and only for what the open island shows).
    void Changed(IslandFace? face, bool preview = true)
    {
        S.Save();
        if (preview && IsActive) Dispatcher.BeginInvoke(() => _island.PreviewSetting(face));
    }

    // ---------------- rows ----------------

    static TextBlock Label(string text, double size, string brush)
    {
        var t = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    void Section(string? header, params FrameworkElement[] rows) => Section(header, rows, null);

    /// A group of rows on a card, as a grouped Form draws a Section: its header above, its footer below.
    void Section(string? header, FrameworkElement[] rows, string? footer)
    {
        if (header != null)
        {
            var h = Label(header, 14, "TextFillColorPrimaryBrush");
            h.FontWeight = FontWeights.SemiBold;
            h.Margin = new Thickness(2, 18, 0, 8);
            Page.Children.Add(h);
        }
        var list = new StackPanel();
        for (int i = 0; i < rows.Length; i++)
        {
            if (i > 0)
            {
                var line = new Border { Height = 1 };
                line.SetResourceReference(Border.BackgroundProperty, "DividerStrokeColorDefaultBrush");
                list.Children.Add(line);
            }
            list.Children.Add(rows[i]);
        }
        var card = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Child = list };
        if (header == null) card.Margin = new Thickness(0, 14, 0, 0);
        card.SetResourceReference(Border.BackgroundProperty, "CardBackgroundFillColorDefaultBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "CardStrokeColorDefaultBrush");
        Page.Children.Add(card);
        if (footer != null)
        {
            var f = Label(footer, 12, "TextFillColorSecondaryBrush");
            f.Margin = new Thickness(2, 6, 0, 0);
            Page.Children.Add(f);
        }
    }

    /// A row's label (its title, and a caption when it earns one) with its control at the end.
    static FrameworkElement Row(string title, string? caption, UIElement? control, UIElement? icon = null)
    {
        var g = new Grid { Margin = new Thickness(16, 10, 16, 10), MinHeight = 28 };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        if (icon is FrameworkElement fi)
        {
            fi.Margin = new Thickness(0, 0, 10, 0); fi.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(fi);
        }
        var label = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        label.Children.Add(Label(title, 14, "TextFillColorPrimaryBrush"));
        if (caption != null)
        {
            var c = Label(caption, 12, "TextFillColorSecondaryBrush");
            c.Margin = new Thickness(0, 2, 0, 0);
            label.Children.Add(c);
        }
        Grid.SetColumn(label, 1);
        g.Children.Add(label);
        if (control is FrameworkElement fc)
        {
            fc.Margin = new Thickness(16, 0, 0, 0); fc.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(fc, 2);
            g.Children.Add(fc);
        }
        return g;
    }

    CheckBox Switch(bool on, Action<bool> set)
    {
        var s = new CheckBox { Style = (Style)FindResource("Switch"), IsChecked = on };
        s.Click += (_, _) => set(s.IsChecked == true);
        return s;
    }

    FrameworkElement SwitchRow(string title, string? caption, bool on, Action<bool> set)
    {
        var s = Switch(on, set);
        System.Windows.Automation.AutomationProperties.SetName(s, title);
        return Row(title, caption, s);
    }

    /// His `.pickerStyle(.segmented)`: the options side by side, one chosen.
    FrameworkElement Segmented((string Value, string Title)[] options, string? chosen, Action<string> pick)
    {
        string group = "seg" + ++_group;
        var bar = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (value, title) in options)
        {
            var b = new RadioButton { Style = (Style)FindResource("Segment"), GroupName = group, Content = title, IsChecked = value == chosen };
            b.Checked += (_, _) => { if (value != chosen) pick(value); };
            bar.Children.Add(b);
        }
        var box = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Child = bar };
        box.SetResourceReference(Border.BackgroundProperty, "SubtleFillColorSecondaryBrush");
        box.SetResourceReference(Border.BorderBrushProperty, "ControlStrokeColorDefaultBrush");
        return box;
    }

    /// A number with its unit, and a stepper. Lengths and counts: no preview of their own beyond the face.
    FrameworkElement StepperRow(string title, Func<int> get, Action<int> set, int min, int max, string unit)
    {
        var value = Label("", 14, "TextFillColorSecondaryBrush");
        value.VerticalAlignment = VerticalAlignment.Center;
        value.Margin = new Thickness(0, 0, 10, 0);
        System.Windows.Documents.Typography.SetNumeralAlignment(value, FontNumeralAlignment.Tabular);
        var less = new RepeatButton { Content = "", FontFamily = IsleStyle.Icons, FontSize = 11, Width = 34, Height = 30, Padding = new Thickness(0) };
        var more = new RepeatButton { Content = "", FontFamily = IsleStyle.Icons, FontSize = 11, Width = 34, Height = 30, Padding = new Thickness(0), Margin = new Thickness(4, 0, 0, 0) };
        void Show()
        {
            int v = Math.Clamp(get(), min, max);
            value.Text = unit.Length == 0 ? $"{v}" : $"{v} {unit}";
            less.IsEnabled = v > min; more.IsEnabled = v < max;
        }
        void Step(int d)
        {
            int v = Math.Clamp(get() + d, min, max);
            if (v == get()) return;
            set(v); Show(); Changed(IslandFace.Pomodoro);
        }
        System.Windows.Automation.AutomationProperties.SetName(less, "Decrease " + title);
        System.Windows.Automation.AutomationProperties.SetName(more, "Increase " + title);
        less.Click += (_, _) => Step(-1);
        more.Click += (_, _) => Step(1);
        Show();
        var box = new StackPanel { Orientation = Orientation.Horizontal };
        box.Children.Add(value); box.Children.Add(less); box.Children.Add(more);
        return Row(title, null, box);
    }

    /// A sound: its switch and, only while it's on, a menu of the four beside it. Switching on plays the current
    /// pick and choosing another plays that, so the choice is made by ear.
    FrameworkElement SoundRow(string title, string? caption, Func<bool> on, Action<bool> setOn, Func<string> sound, Action<string> setSound, bool preview = false)
    {
        var menu = new ComboBox { MinWidth = 120, Margin = new Thickness(0, 0, 10, 0) };
        foreach (var (_, t) in Sounds.All) menu.Items.Add(t);
        menu.SelectedIndex = Math.Max(0, Array.FindIndex(Sounds.All, s => s.Name == sound()));
        menu.Visibility = on() ? Visibility.Visible : Visibility.Collapsed;
        menu.SelectionChanged += (_, _) =>
        {
            if (menu.SelectedIndex < 0) return;
            var name = Sounds.All[menu.SelectedIndex].Name;
            if (name == sound()) return;
            setSound(name); Changed(null, preview); Sounds.Play(name);
        };
        var sw = Switch(on(), v =>
        {
            setOn(v); Changed(null, preview);
            menu.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            if (v) Sounds.Play(sound());
        });
        System.Windows.Automation.AutomationProperties.SetName(sw, title);
        System.Windows.Automation.AutomationProperties.SetName(menu, title + " sound");
        var box = new StackPanel { Orientation = Orientation.Horizontal };
        box.Children.Add(menu); box.Children.Add(sw);
        return Row(title, caption, box);
    }
}
