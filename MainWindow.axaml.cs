using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Svg.Skia;
using Newtonsoft.Json.Linq;

namespace MDRG_Analyzer_Multi_Platform;

public partial class MainWindow : Window
{
    private const string AppVersion = "2.0.1";
    private const string RepoUrl = "https://github.com/Wehrmachtserdbeere/MDRG-Analyzer";
    private const string DeveloperWebsite = "https://wehrmachtserdbeere.github.io/";
    private const string MdrgServerLink = "https://discord.gg/inccel";
    private const string StrawberryLink = "https://discord.gg/9EAGVZUt2Y";

    private SaveDocument? _save;
    private int _slot = -1;
    private bool _isSaving;
    private AppTheme? _currentTheme;
    private string? _logoPath;
    private bool _logoWhite;
    private readonly CancellationTokenSource _updateCheckCts = new();

    public MainWindow()
    {
        InitializeComponent();
        LoadImages();
        ChangeLanguage("en");
        // Build the Debug tab's wrapped rows only when the tab is first shown.
        tabPage3.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && tabPage3.IsVisible) BuildDebugRows();
        };
        Opened += async (_, _) =>
        {
            await CheckForUpdate(isStartup: true);
        };
        Closed += (_, _) =>
        {
            // Abort any in-flight update check so a hung request can't outlive the window.
            _updateCheckCts.Cancel();
            _updateCheckCts.Dispose();
        };
    }

    // ---------------------------------------------------------------- Loading

    /// <summary>JSON key -> the text box that shows it.</summary>
    private Dictionary<string, TextBox> Bindings() => new()
    {
        ["botName"] = botNameBox,
        ["money"] = moneyTextBox,
        ["gameVersion"] = gameVersionBox,
        ["playerName"] = playerNameBox,
        ["casinoTokens"] = casinoTokenBox,
        ["_lust"] = botLustBox,
        ["_sympathy"] = botSympathyBox,
        ["_longing"] = botLongingBox,
        ["inteligence"] = botIntBox,
        ["stage"] = gameStageBox,
        ["subs"] = subsTextBox,
        ["followers"] = followersTextBox,
        ["streamedFor"] = totalStreamTimeRawBox,
        ["moneyEarnedFromDonations"] = streamDonations,
        ["longestStream"] = longestStreamRawBox,
        ["timesCameInside"] = timesCumInsideVag,
        ["timesCameInsideAnal"] = timesCumInsideAss,
        ["timesCameInMouth"] = timesCumInsideOral,
        ["timesCameOutside"] = cameOutsideBox,
        ["streamCount"] = streamCountBox,
        ["timesLostChess"] = timesLostChessBox,
        ["timesWonChess"] = timesWonChessBox,
        ["timesLostOldMaid"] = timesLostOldMaidBox,
        ["timesWonOldMaid"] = timesWonOldMaidBox,
        ["timesRanAwayOldMaid"] = timesRanAwayOldMaidBox,
        ["timesLostWordChain"] = timesLostWordChainBox,
        ["timesWonWordChain"] = timesWonWordChainBox,
        ["vinegaraEffectEnd"] = vinegaraEndBox,
        ["deathGripEffectEnd"] = deathGripEffectEndBox,
        ["timesWentToChurch"] = churchAmountBox,
        ["lastMentalHealthInfoAt"] = lastMentalHealthInfoAtBox,
        ["lastHungerInfoAt"] = lastHungerInfoAtBox,
        ["lastHeadpatedAt"] = lastHeadpatedAtBox,
        ["lastBotStartedTalkAt"] = lastBotStartedTalkAtBox,
        ["lastStreamedAt"] = lastStreamedAtBox,
        ["lastOutsideWithBotAt"] = lastOutsideWithBotAtBox,
        ["lastEquipmentAt"] = lastEquipmentAtBox,
        ["lastInteractAt"] = lastInteractAtBox,
        ["lastFuckedAt"] = lastFuckedAtBox,
        ["lastWokeUpAt"] = lastWokeUpAtBox,
        ["lastWentToChurchAt"] = lastWentToChurchAtBox,
        ["lastWorkedAtDay"] = lastWorkedAtDayBox,
        ["nunPoints"] = nunPointsBox,
        ["priestBotPoints"] = priestBotPointsBox,
        ["lastCuddledAt"] = lastCuddledAtBox,
        ["_maxCum"] = maxCumBox,
        ["_remainingCum"] = currentCumBox,
        ["_health"] = playerHealthBox,
        ["_stamina"] = currentStaminaBox,
        ["_mentalHealth"] = mentalHealthBox,
        ["_mood"] = botMoodBox,
        ["_cumInside"] = cumInPussy,
        ["_cumInsideAnal"] = cumInAss,
        ["_cumInsideStomach"] = cumInStomach,
        ["mlCameInMouth"] = mlCameInMouthBox,
        ["mlOfCumWasted"] = mlCumWastedBox,
        ["search"] = searchTextBox,
        ["_uniqueConversationsLeft"] = uniqueConversationsLeftTextBox,
        ["_currentHorniness"] = currentHorninessTextBox,
        ["_satiation"] = satiationTextBox,
        ["weeklyRent"] = weeklyRentTextBox,
    };

    private async void LoadToolStripMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Loc.S("openFileDialogTitle"),
            FileTypeFilter = ParseFilter(Loc.S("openFileDialogFilter")),
            AllowMultiple = false
        });
        var path = files.Count > 0 ? files[0].TryGetLocalPath() : null;
        if (path == null) return;

        try
        {
            var save = SaveDocument.Load(path);
            int count = save.SlotCount;
            _save = save;
            _slot = -1;
            AddRadioButtons(count);
            ClearValues(); // don't keep showing the previous file's values until a slot is picked
            InvalidateDebugRows(); // no serialization here; the Debug tab re-reads _save when shown
        }
        catch (InvalidSaveFileException ex)
        {
            await Error(InvalidSaveMessage(ex));
        }
        catch (Exception ex)
        {
            await Error(Loc.S("SavedataLoadingUnknownError") + ex.Message);
        }
    }

    // Turns a WinForms filter ("Name|*.a;*.b|Name2|*.*") into Avalonia file types.
    private static List<FilePickerFileType>? ParseFilter(string filter)
    {
        var parts = filter.Split('|');
        var types = new List<FilePickerFileType>();
        for (int i = 0; i + 1 < parts.Length; i += 2)
            types.Add(new FilePickerFileType(parts[i]) { Patterns = parts[i + 1].Split(';') });
        return types.Count > 0 ? types : null;
    }

    private void AddRadioButtons(int count)
    {
        flowLayoutPanel1.Children.Clear();
        for (int i = 0; i < count; i++)
        {
            var radio = new RadioButton
            {
                GroupName = "saveSlots",
                Tag = i,
                Margin = new Avalonia.Thickness(0, 0, 12, 0)
            };
            radio.IsCheckedChanged += RadioButton_CheckedChanged;
            flowLayoutPanel1.Children.Add(radio);
        }
        LabelRadioButtons();
    }

    private void LabelRadioButtons()
    {
        foreach (var radio in flowLayoutPanel1.Children.OfType<RadioButton>())
            radio.Content = Loc.S("RadioButtonFileText").Replace("{0}", ((int)radio.Tag! + 1).ToString());
    }

    private async void RadioButton_CheckedChanged(object? sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton { IsChecked: true, Tag: int index }) return;
        _slot = index;
        await ReloadValues();
    }

    /// <summary>
    /// Clears every save-derived value so a freshly loaded file doesn't show stale data
    /// from the previous file until the user picks a slot.
    /// </summary>
    private void ClearValues()
    {
        foreach (var box in Bindings().Values)
            box.Text = "";
        notesTextBox.Text = "";
        rentTextBox.Text = "";
        weekdayTextBox.Text = "";
        totalStreamTimeFormattedBox.Text = "";
        longestStreamFormattedBox.Text = "";
        gameTimeRaw.Text = "";
        gameTimeFormatted.Text = "";
        saveSlotBox.Text = saveSlotBoxBot.Text = saveSlotBoxGen.Text = infoSaveBox.Text = "";
        lightswitchCheckbox.IsChecked = false;
        foreach (var list in new[] { checkedListBox1, checkedListBox2, websitesCheckBoxes })
            foreach (var box in Boxes(list))
                box.IsChecked = false;
    }

    private async Task ReloadValues()
    {
        if (_save == null || _slot < 0) return;
        try
        {
            var data = _save.SaveData(_slot);

            foreach (var (key, box) in Bindings())
                box.Text = SaveDocument.Display(data[key]); // blank if this slot lacks it

            string status = SaveDocument.Display(data["statusText"]);
            rentTextBox.Text = status;
            weekdayTextBox.Text = Loc.S(WeekdayKey(status));

            notesTextBox.Text = _save.Notes(_slot);
            lightswitchCheckbox.IsChecked = SaveDocument.ReadBool(data["lightSwitchOn"]);

            string slotText = $"{_save.SlotNumber(_slot) + 1}"; // in-game slot number
            saveSlotBox.Text = saveSlotBoxBot.Text = saveSlotBoxGen.Text = infoSaveBox.Text = slotText;

            totalStreamTimeFormattedBox.Text = FormatMinutes(totalStreamTimeRawBox.Text);
            longestStreamFormattedBox.Text = FormatMinutes(longestStreamRawBox.Text);
            gameTimeRaw.Text = $"{_save.IngameTime(_slot)}";
            gameTimeFormatted.Text = FormatMinutes(gameTimeRaw.Text);

            Tick(websitesCheckBoxes, _save.VisitedWebsites);
            var achievements = _save.Achievements;
            Tick(checkedListBox1, achievements);
            Tick(checkedListBox2, achievements);
        }
        catch (InvalidSaveFileException ex)
        {
            await Error(InvalidSaveMessage(ex));
        }
        catch (Exception ex)
        {
            await Error(Loc.S("SavedataLoadingUnknownError") + ex.Message);
        }
    }

    /// <summary>
    /// Maps a rejected save file to the localized message the original WinForms app showed.
    /// Empty "savedata" means the file was never exported by the game; "null" savedata gets
    /// its own hint. Everything else falls back to the generic invalid-file message.
    /// </summary>
    private static string InvalidSaveMessage(InvalidSaveFileException ex) => ex.Kind switch
    {
        InvalidSaveKind.EmptySavedata => Loc.S("SavedataLoadingNoSavedataErrorText"),
        InvalidSaveKind.NullSavedata => Loc.S("SavedataLoadingNullErrorText"),
        _ => Loc.S("InvalidSaveFileError") + "\n\n" + ex.Message
    };

    private static string FormatMinutes(string? raw)
    {
        if (!long.TryParse(raw, out var m)) return "";
        m = Math.Max(m, 0); // Negative durations are invalid data; clamp so we never print e.g. "0d;-1h;-30m".
        return $"{m / 1440}d;{m % 1440 / 60}h;{m % 60}m";
    }

    private static IEnumerable<CheckBox> Boxes(ListBox list) => list.Items.OfType<CheckBox>();

    private static void Tick(ListBox list, HashSet<string> values)
    {
        foreach (var box in Boxes(list))
            if (box.Tag is string name) // skip boxes without a string Tag instead of throwing
                box.IsChecked = values.Contains(name);
    }

    // Returns the names (stored in each CheckBox's Tag) of the given checkboxes as a List<string>.
    // Boxes whose Tag is not a string are skipped rather than throwing.
    // The [.. ...] is a C# 12 collection expression that spreads the Select results into a new list.
    private static List<string> Names(IEnumerable<CheckBox> boxes) => [.. boxes.Select(b => b.Tag).OfType<string>()];

    // ---------------------------------------------------------------- Saving

    private async void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        if (_save == null || _slot < 0)
        {
            await Error(Loc.S("SavedataSavingErrorText"));
            return;
        }

        // A save is already running.
        if (_isSaving) return;
        _isSaving = true;
        // Give the User an indication that we're saving rn.
        saveButton.IsEnabled = false;

        var achievementBoxes = Boxes(checkedListBox1).Concat(Boxes(checkedListBox2)).ToList();
        var websiteBoxes = Boxes(websitesCheckBoxes).ToList();
        try
        {
            _save.Save(_slot, new SaveDocument.Edits(
                Bindings().ToDictionary(p => p.Key, p => p.Value.Text ?? ""),
                lightswitchCheckbox.IsChecked == true,
                notesTextBox.Text ?? "",
                Names(achievementBoxes),
                Names(achievementBoxes.Where(b => b.IsChecked == true)),
                Names(websiteBoxes),
                Names(websiteBoxes.Where(b => b.IsChecked == true))));

            await Dialogs.Show(this, Loc.S("GenericSuccessCaption"), Loc.S("SavedataSavingSuccessText"));
        }
        catch (Exception ex)
        {
            await Error(Loc.S("SavedataSavingErrorText") + "\n\n" + ex.Message);
        }
        finally
        {
            // We are no longer actively saving, we can start saving again.
            _isSaving = false;
            // Give the User an indication that we're done saving, unless they manage to uncheck the consent box.
            saveButton.IsEnabled = saveEditConsentBox.IsChecked == true;
        }
    }

    private async void CreateBackupButton_Click(object? sender, RoutedEventArgs e)
    {
        if (_save == null)
        {
            await Error(Loc.S("BackupNoFileSelectedText"));
            return;
        }
        try
        {
            var directory = Path.GetDirectoryName(_save.FilePath)!;
            int highest = Directory.GetFiles(directory, "save_backup_*.mdrg")
                .Select(f => BackupRegex().Match(Path.GetFileName(f)))
                .Where(m => m.Success)
                .Select(m => int.TryParse(m.Groups[1].Value, out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();
            var backup = Path.Combine(directory, $"save_backup_{highest + 1}.mdrg");
            File.Copy(_save.FilePath, backup);
            await Dialogs.Show(this, Loc.S("GenericSuccessCaption"), Loc.S("BackupSuccessText") + backup);
        }
        catch (Exception ex)
        {
            await Error(ex.Message);
        }
    }

    [GeneratedRegex(@"^save_backup_(\d+)\.mdrg$")]
    private static partial Regex BackupRegex();

    private void SaveEditConsentBox_CheckedChanged(object? sender, RoutedEventArgs e)
    {
        bool unlocked = saveEditConsentBox.IsChecked == true;
        foreach (var group in new[] { groupBox3, groupBox15, groupBox25, saveEditGroupBox, groupBox4, groupBox5 })
            ToggleControls(group, unlocked);
        websitesCheckBoxes.IsEnabled = unlocked;
    }

    // True for boxes that show derived or static text and are not part of Bindings(),
    // so any edit to them would be silently discarded on save. They must never become
    // editable via the save-edit toggle.
    private bool IsDisplayOnly(TextBox box) =>
        box == weekdayTextBox || box == rentTextBox ||
        box == totalStreamTimeFormattedBox || box == longestStreamFormattedBox ||
        box == gameTimeRaw || box == gameTimeFormatted ||
        box == saveSlotBox || box == saveSlotBoxBot || box == saveSlotBoxGen || box == infoSaveBox ||
        box.Name?.StartsWith("richTextBox") == true;

    private void ToggleControls(Canvas group, bool unlocked)
    {
        foreach (var child in group.Children)
        {
            switch (child)
            {
                case TextBox box when !IsDisplayOnly(box):
                    box.IsReadOnly = !unlocked;
                    break;
                case Button or ListBox: // Button includes CheckBox
                    child.IsEnabled = unlocked;
                    break;
                case Canvas inner:
                    ToggleControls(inner, unlocked);
                    break;
            }
        }
    }

    // ---------------------------------------------------------------- Language and theme

    private void ChangeLanguage(string culture)
    {
        Loc.Load(culture);
        ApplyTexts();
        versionBox.Text = AppVersion;

        var items = languageToolStripMenuItem.Items.OfType<MenuItem>().ToList();
        var selected = items.FirstOrDefault(i => ((string)i.Tag!).Split('-')[0] == Loc.Language) ?? englishToolStripMenuItem;
        Mark(items, selected);

        LabelRadioButtons();
        PopulateThemeMenu();
    }

    // Applies "controlName.Text" from the resx to every named control.
    private void ApplyTexts()
    {
        var title = Loc.Form("$this.Text");
        if (title != null) Title = title;

        foreach (var control in this.GetLogicalDescendants().OfType<Control>().ToList())
        {
            if (control.Name == null || Loc.Form(control.Name + ".Text") is not { } text) continue;

            switch (control)
            {
                case TabItem tab:
                    tab.Header = text;
                    break;
                case MenuItem menu:
                    menu.Header = Mnemonic(text);
                    break;
                case Button button: // includes CheckBox
                    button.Content = Mnemonic(text);
                    break;
                case TextBlock label:
                    label.Text = text;
                    break;
                // Don't overwrite values already loaded from a save. The richTextBox* and
                // commandsTextBox boxes are exempt because they hold static, translated reference
                // text (never save data) and must be refreshed on every language change; they are
                // read-only, so refreshing them cannot discard user input.
                case TextBox box when _save == null || box.Name!.StartsWith("richTextBox") || box == commandsTextBox:
                    box.Text = text;
                    break;
                case ListBox list when list == debugTextBox && _save == null:
                    ShowDebugText(text);
                    break;
                case Canvas canvas:
                    var header = canvas.Children.OfType<TextBlock>().FirstOrDefault(t => t.Classes.Contains("groupHeader"));
                    header?.Text = text;
                    break;
            }
        }
    }

    // Converts WinForms-style "&" markers to Avalonia's "_" access-key prefix. A "&" only becomes an
    // access key when it starts the string or follows whitespace (e.g. "&File"); a literal "&" inside
    // a word (e.g. "R&B") is left untouched. "&&" still renders as a single literal "&".
    private static string Mnemonic(string text) =>
        MnemonicRegex().Replace(text.Replace("_", "__"), m =>
        {
            var prefix = m.Groups[1].Value;
            var ch = m.Groups[2].Value;
            return ch == "&" ? prefix + "&" : prefix + "_&" + ch;
        });

    [GeneratedRegex(@"(^|\s)&(&|.)")]
    private static partial Regex MnemonicRegex();

    // The game writes statusText in English ("rent today!", "rent in 3 days"). Parsing the
    // day count instead of matching exact strings keeps the mapping working across
    // punctuation and plural variations; an unrecognized string still shows "Unknown".
    private static string WeekdayKey(string status)
    {
        var text = status.ToLowerInvariant();
        if (text.Contains("today")) return "WeekDaysMonday";
        var match = RentInDaysRegex().Match(text);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var days) && days is >= 1 and <= 7)
            return WeekdayKeys[(7 - days) % 7]; // Rent is always on Monday; count back from there.
        return "WeekDaysUnknown";
    }

    private static readonly string[] WeekdayKeys =
    [
        "WeekDaysMonday", "WeekDaysTuesday", "WeekDaysWednesday", "WeekDaysThursday",
        "WeekDaysFriday", "WeekDaysSaturday", "WeekDaysSunday"
    ];

    [GeneratedRegex(@"rent in (\d+) days?")]
    private static partial Regex RentInDaysRegex();

    private static void Mark(IEnumerable<MenuItem> items, MenuItem selected)
    {
        foreach (var item in items)
        {
            item.ToggleType = MenuItemToggleType.CheckBox;
            item.IsChecked = item == selected;
            item.FontWeight = item == selected ? FontWeight.Bold : FontWeight.Normal;
        }
    }

    private async void ChangeLanguageMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: string culture }) return;
        ChangeLanguage(culture);
        await ReloadValues(); // refreshes translated values such as the weekday

        if (Loc.Language is not ("en" or "de" or "zh"))
            await Dialogs.Show(this, Loc.S("MachineLanguageNoticeCaption"), Loc.S("MachineLanguageNoticeText"));
    }

    private void PopulateThemeMenu()
    {
        themeToolStripMenuItem.Items.Clear();
        foreach (var theme in AppTheme.LoadAll())
        {
            var item = new MenuItem { Header = theme.LocalizedName(Loc.Language), Tag = theme };
            item.Click += ThemeMenuItem_Click;
            themeToolStripMenuItem.Items.Add(item);
        }

        // Re-mark the selected theme so the checkmark survives a rebuild (e.g. after a language change).
        // Match on the full theme identity, not just NameEN: NameEN can be null or duplicated
        // across themes, which would re-mark the wrong entry.
        var items = themeToolStripMenuItem.Items.OfType<MenuItem>().ToList();
        var selected = _currentTheme is { } current
            ? items.FirstOrDefault(i => i.Tag is AppTheme t && SameTheme(t, current))
            : null;
        if (selected != null) Mark(items, selected);
    }

    private static bool SameTheme(AppTheme a, AppTheme b) =>
        a.NameEN == b.NameEN && a.NameDE == b.NameDE && a.NameZH == b.NameZH &&
        a.NameJA == b.NameJA && a.NameES == b.NameES && a.NamePT == b.NamePT &&
        a.BGA == b.BGA && a.BGR == b.BGR && a.BGG == b.BGG && a.BGB == b.BGB &&
        a.FGA == b.FGA && a.FGR == b.FGR && a.FGG == b.FGG && a.FGB == b.FGB;

    private void ThemeMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: AppTheme theme } clicked) return;
        _currentTheme = theme;
        Mark(themeToolStripMenuItem.Items.OfType<MenuItem>(), clicked);

        var background = new SolidColorBrush(theme.Background);
        var foreground = new SolidColorBrush(theme.Foreground);
        double alpha = theme.BGA / 255.0; // 0.0 = invisible, 1.0 = solid
        double colorBrightness = 0.299 * theme.BGR + 0.587 * theme.BGG + 0.114 * theme.BGB;
        double brightness = alpha * colorBrightness + (1 - alpha) * 128; // blend with mid-gray
        RequestedThemeVariant = brightness < 128 ? ThemeVariant.Dark : ThemeVariant.Light;
        _logoWhite = brightness <= 127; // white logo on dark backgrounds, black otherwise
        UpdateLogo();

        Resources["SystemRegionBrush"] = background;
        foreach (var state in new[] { "", "PointerOver", "Focused" })
        {
            Resources["TextControlBackground" + state] = background;
            Resources["TextControlForeground" + state] = foreground;
        }
        Background = background;
        Foreground = foreground;
    }

    // ---------------------------------------------------------------- Images, links, small buttons

    private void LoadImages()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Assets", "Images");
        _logoPath = Path.Combine(folder, "logo.svg");
        var picture = Path.Combine(folder, "pictureBox2.png");
        var icon = Path.Combine(folder, "app.ico");
        UpdateLogo();
        if (File.Exists(picture)) pictureBox2.Source = LoadBitmap(picture);
        if (File.Exists(icon)) Icon = new WindowIcon(icon);
    }

    // The SVG shapes carry no fill attribute, so a CSS rule is the simplest way to recolor
    // the whole logo without editing the file. The source is recreated because SvgSource.Css
    // is init-only.
    private void UpdateLogo()
    {
        if (_logoPath is null || !File.Exists(_logoPath)) return;
        if (_currentTheme is null)
        {
            // No theme picked yet: follow the effective (system) theme variant so the
            // logo is visible on startup even when the OS defaults to dark.
            _logoWhite = ActualThemeVariant == ThemeVariant.Dark;
        }
        if (pictureBox1.Source is SvgImage previous) previous.Source?.Dispose();
        var fill = _logoWhite ? "#FFFFFF" : "#000000";
        pictureBox1.Source = new SvgImage
        {
            Source = new SvgSource((Uri?)null) { Path = _logoPath, Css = $"path, polygon {{ fill: {fill}; }}" }
        };
    }

    // Open the file ourselves and dispose the stream right after decoding, so the file
    // handle is never left open. (Avalonia's Bitmap(string) overload happens to dispose it
    // too, but that is an implementation detail we should not rely on.)
    private static Bitmap LoadBitmap(string path)
    {
        using var stream = File.OpenRead(path);
        return new Bitmap(stream);
    }

    // Works on Windows, Linux and macOS (the old "cmd /C start" was Windows only).
    private async void Open(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            // The OS may have no handler for this file type (e.g. .md on Linux/macOS).
            // Fall back to showing the text content of local files instead of just erroring.
            if (File.Exists(target))
            {
                try
                {
                    await SafeShow(Path.GetFileName(target), await File.ReadAllTextAsync(target));
                    return;
                }
                catch { /* couldn't read it either; fall through to the error below */ }
            }
            await Error($"{target}\n\n{ex.Message}");
        }
    }

    /// <summary>
    /// Runs SafeShow with a GenericErrorCaption. If you want to have a custom caption, use SafeShow() instead.
    /// </summary>
    /// <param name="text">The Dialog Body Text</param>
    /// <returns>The button the user clicked, or null if the window was closed.</returns>
    private Task<string?> Error(string text) => SafeShow(Loc.S("GenericErrorCaption"), text);

    private void Button1_Click(object? sender, RoutedEventArgs e) => achievementsPanel.IsVisible = !achievementsPanel.IsVisible;
    private void Button2_Click(object? sender, RoutedEventArgs e) => visitedWebsiteGroupBox.IsVisible = !visitedWebsiteGroupBox.IsVisible;
    private void ExitToolStripMenuItem_Click(object? sender, RoutedEventArgs e) => Close();
    private void ReportABugToolStripMenuItem_Click(object? sender, RoutedEventArgs e) => Open(RepoUrl + "/issues");
    private void SuggestAFeatureToolStripMenuItem_Click(object? sender, RoutedEventArgs e) => Open(RepoUrl + "/discussions/categories/ideas");
    private void QuickLinkToGitHubToolStripMenuItem_Click(object? sender, RoutedEventArgs e) => Open(RepoUrl);
    private void DonateToolStripMenuItem_Click(object? sender, RoutedEventArgs e) => Open("https://ko-fi.com/strawberrysoftware");
    private void MDRGDiscordToolStripMenuItem_Click(object? sender, RoutedEventArgs e) => Open(MdrgServerLink);
    private void StrawberrySoftwareDiscordToolStripMenuItem_Click(object? sender, RoutedEventArgs e) => Open(StrawberryLink);
    private void PictureBox1_Click(object? sender, PointerPressedEventArgs e) => Open(DeveloperWebsite);

    private void OpenReadmeToolStripMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        var readme = Path.Combine(AppContext.BaseDirectory, "README.md");
        if (File.Exists(readme)) Open(readme);
    }

    private async void EditInfoButton_Click(object? sender, RoutedEventArgs e) =>
        await Dialogs.Show(this, Loc.S("EditInfoButtonCaption"), Loc.S("EditInfoButtonText"));

    private async void GuideButton_Click(object? sender, RoutedEventArgs e) =>
        await Dialogs.Show(this, Loc.S("GuideAndInstructionsCaption"), Loc.S("GuideAndInstructionsText"));

    private async void ExtraCreditsButton_Click(object? sender, RoutedEventArgs e) =>
        await Dialogs.Show(this, Loc.S("ExtraCreditsCaption"), Loc.S("ExtraCreditsText"));

    // ---------------------------------------------------------------- Updates

    private async void CheckForUpdatesToolStripMenuItem_Click(object? sender, RoutedEventArgs e) =>
        await CheckForUpdate(isStartup: false);

    private async Task CheckForUpdate(bool isStartup)
    {
        while (true)
        {
            string failure;
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Add("User-Agent", "MDRG-Analyzer/" + AppVersion); // required by GitHub
                using var response = await http.GetAsync("https://api.github.com/repos/Wehrmachtserdbeere/MDRG-Analyzer/releases/latest", _updateCheckCts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    await Error(Loc.S("GitResponseCouldNotCheckForUpdateText") + response.StatusCode);
                    return;
                }

                var tag = JObject.Parse(await response.Content.ReadAsStringAsync(_updateCheckCts.Token))["tag_name"]?.ToString();
                if (!Version.TryParse(tag?.TrimStart('v'), out var latest))
                {
                    await SafeShow(Loc.S("GenericErrorCaption"), Loc.S("GitResponseInvalidVersionFormatText"));
                    return;
                }

                var current = Version.Parse(AppVersion);
                if (current < latest)
                {
                    var text = Loc.S("GitResponseNewVersionAvailableText1") + current
                             + Loc.S("GitResponseNewVersionAvailableText2") + latest
                             + Loc.S("GitResponseNewVersionAvailableText3");
                    var yes = Loc.S("DialogYes");
                    if (await SafeShow(Loc.S("GitResponseNewVersionAvailableCaption"), text, yes, Loc.S("DialogNo")) == yes)
                        Open(RepoUrl + "/releases/latest");
                }
                else if (!isStartup)
                {
                    await SafeShow(Loc.S("GitResponseNewestVersionCaption"), Loc.S("GitResponseNewestVersionText"));
                }
                return;
            }
            catch (OperationCanceledException) { return; } // Window closed; stop quietly.
            catch (HttpRequestException ex) { failure = Loc.S("HttpRequestExceptionMessageText") + ex.Message; }
            catch (Exception ex) { failure = Loc.S("HttpRequestUnknownErrorMessageText") + ex.Message; }

            var retry = Loc.S("DialogRetry");
            if (await SafeShow(Loc.S("GenericErrorCaption"), failure, retry, Loc.S("DialogCancel")) != retry)
                return;
        }
    }

    private async Task<string?> SafeShow(string title, string text, params string[] buttons)
    {
        // The window is gone, don't bother.
        if (!IsLoaded || !IsVisible) return null;
        try
        {
            return await Dialogs.Show(this, title, text, buttons);
        }
        catch (ObjectDisposedException) { return null; }
        catch (InvalidOperationException) { return null; }
    }
}
