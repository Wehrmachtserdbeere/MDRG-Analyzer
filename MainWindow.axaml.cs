using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Newtonsoft.Json.Linq;

namespace MDRG_Analyzer_Multi_Platform;

public partial class MainWindow : Window
{
    private const string AppVersion = "2.0.0";
    private const string RepoUrl = "https://github.com/Wehrmachtserdbeere/MDRG-Analyzer";
    private const string DeveloperWebsite = "https://wehrmachtserdbeere.github.io/";
    private const string MdrgServerLink = "https://discord.gg/inccel";
    private const string StrawberryLink = "https://discord.gg/9EAGVZUt2Y";

    private SaveDocument? _save;
    private int _slot = -1;

    public MainWindow()
    {
        InitializeComponent();
        LoadImages();
        ChangeLanguage("en");
        Opened += async (_, _) =>
        {
            await CheckForUpdate(isStartup: true);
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
            ShowDebugText(save.Content);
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
            weekdayTextBox.Text = Loc.S(status.ToLowerInvariant() switch
            {
                "rent today!" or "rent in 7 days" => "WeekDaysMonday",
                "rent in 1 day" => "WeekDaysSunday",
                "rent in 2 days" => "WeekDaysSaturday",
                "rent in 3 days" => "WeekDaysFriday",
                "rent in 4 days" => "WeekDaysThursday",
                "rent in 5 days" => "WeekDaysWednesday",
                "rent in 6 days" => "WeekDaysTuesday",
                _ => "WeekDaysUnknown"
            });

            notesTextBox.Text = _save.Notes(_slot);
            lightswitchCheckbox.IsChecked = data.Value<bool?>("lightSwitchOn") ?? false;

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
        catch (Exception ex)
        {
            await Error(Loc.S("SavedataLoadingUnknownError") + ex.Message);
        }
    }

    private static string FormatMinutes(string? raw) =>
        long.TryParse(raw, out var m) ? $"{m / 1440}d;{m % 1440 / 60}h;{m % 60}m" : "";

    private static IEnumerable<CheckBox> Boxes(ListBox list) => list.Items.OfType<CheckBox>();

    private static void Tick(ListBox list, HashSet<string> values)
    {
        foreach (var box in Boxes(list))
            box.IsChecked = values.Contains((string)box.Tag!);
    }

    private static List<string> Names(IEnumerable<CheckBox> boxes) => boxes.Select(b => (string)b.Tag!).ToList();

    // ---------------------------------------------------------------- Saving

    private async void SaveButton_Click(object? sender, RoutedEventArgs e)
    {
        if (_save == null || _slot < 0)
        {
            await Error(Loc.S("SavedataSavingErrorText"));
            return;
        }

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
                .Select(f => Regex.Match(Path.GetFileName(f), @"^save_backup_(\d+)\.mdrg$"))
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

    private void SaveEditConsentBox_CheckedChanged(object? sender, RoutedEventArgs e)
    {
        foreach (var group in new[] { groupBox3, groupBox15, groupBox25, saveEditGroupBox, groupBox4, groupBox5 })
            ToggleControls(group);
        websitesCheckBoxes.IsEnabled = !websitesCheckBoxes.IsEnabled;
    }

    private void ToggleControls(Canvas group)
    {
        foreach (var child in group.Children)
        {
            switch (child)
            {
                case TextBox box when box != weekdayTextBox && box != rentTextBox:
                    box.IsReadOnly = !box.IsReadOnly;
                    break;
                case Button or ListBox: // Button includes CheckBox
                    child.IsEnabled = !child.IsEnabled;
                    break;
                case Canvas inner:
                    ToggleControls(inner);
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
                // Don't overwrite values already loaded from a save.
                case TextBox box when _save == null || box.Name!.StartsWith("richTextBox") || box == commandsTextBox:
                    box.Text = text;
                    break;
                case ListBox list when list == debugTextBox && _save == null:
                    ShowDebugText(text);
                    break;
                case Canvas canvas:
                    var header = canvas.Children.OfType<TextBlock>().FirstOrDefault(t => t.Classes.Contains("groupHeader"));
                    if (header != null) header.Text = text;
                    break;
            }
        }
    }

    private static string Mnemonic(string text) =>
        Regex.Replace(text.Replace("_", "__"), "&(&|.)", m => m.Groups[1].Value == "&" ? "&" : "_" + m.Groups[1].Value);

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
    }

    private void ThemeMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: AppTheme theme } clicked) return;
        Mark(themeToolStripMenuItem.Items.OfType<MenuItem>(), clicked);

        var background = new SolidColorBrush(theme.Background);
        var foreground = new SolidColorBrush(theme.Foreground);
        double brightness = 0.299 * theme.BGR + 0.587 * theme.BGG + 0.114 * theme.BGB;
        RequestedThemeVariant = brightness < 128 ? ThemeVariant.Dark : ThemeVariant.Light;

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
        var logo = Path.Combine(folder, "logo.png");
        var picture = Path.Combine(folder, "pictureBox2.png");
        var icon = Path.Combine(folder, "app.ico");
        if (File.Exists(logo)) pictureBox1.Source = new Bitmap(logo);
        if (File.Exists(picture)) pictureBox2.Source = new Bitmap(picture);
        if (File.Exists(icon)) Icon = new WindowIcon(icon);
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
            await Error($"{target}\n\n{ex.Message}");
        }
    }

    private Task Error(string text) => Dialogs.Show(this, Loc.S("GenericErrorCaption"), text);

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
                http.DefaultRequestHeaders.Add("User-Agent", "request"); // required by GitHub
                using var response = await http.GetAsync("https://api.github.com/repos/Wehrmachtserdbeere/MDRG-Analyzer/releases/latest");

                if (!response.IsSuccessStatusCode)
                {
                    await Error(Loc.S("GitResponseCouldNotCheckForUpdateText") + response.StatusCode);
                    return;
                }

                var tag = JObject.Parse(await response.Content.ReadAsStringAsync())["tag_name"]?.ToString();
                if (!Version.TryParse(tag?.TrimStart('v'), out var latest))
                {
                    await Error(Loc.S("GitResponseInvalidVersionFormatText"));
                    return;
                }

                var current = Version.Parse(AppVersion);
                if (current < latest)
                {
                    var text = Loc.S("GitResponseNewVersionAvailableText1") + current
                             + Loc.S("GitResponseNewVersionAvailableText2") + latest
                             + Loc.S("GitResponseNewVersionAvailableText3");
                    if (await Dialogs.Show(this, Loc.S("GitResponseNewVersionAvailableCaption"), text, "Yes", "No") == "Yes")
                        Open(RepoUrl + "/releases/latest");
                }
                else if (!isStartup)
                {
                    await Dialogs.Show(this, Loc.S("GitResponseNewestVersionCaption"), Loc.S("GitResponseNewestVersionText"));
                }
                return;
            }
            catch (HttpRequestException ex) { failure = Loc.S("HttpRequestExceptionMessageText") + ex.Message; }
            catch (Exception ex) { failure = Loc.S("HttpRequestUnknownErrorMessageText") + ex.Message; }

            if (await Dialogs.Show(this, Loc.S("GenericErrorCaption"), failure, "Retry", "Cancel") != "Retry")
                return;
        }
    }
}
