// made by c4brky
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ShiftMaker.Helpers;
using ShiftMaker.Models;
using ShiftMaker.Services;

namespace ShiftMaker.Views;

public partial class CustomizeWindow : Window
{
    public CustomizationSettings WorkingSettings { get; private set; }
    private readonly IReadOnlyList<PersonConfig> _people;
    private readonly DateTime _weekStartDate;
    private UpdateCheckResult? _latestUpdateCheck;
    private bool _isInitializing = true;

    private AppLanguage Lang => WorkingSettings.Language;

    private class FullDayOption
    {
        public string? PersonId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public override string ToString() => DisplayName;
    }

    public CustomizeWindow(
        CustomizationSettings currentSettings,
        IReadOnlyList<PersonConfig> people,
        DateTime? weekStartDate = null,
        UpdateCheckResult? latestUpdateCheck = null)
    {
        Resources.Add("BoolToVis", new BooleanToVisibilityConverter());
        InitializeComponent();

        _people = people;
        _weekStartDate = (weekStartDate ?? DateTime.Today).Date;
        _latestUpdateCheck = latestUpdateCheck;
        WorkingSettings = currentSettings.Clone();
        DataContext = WorkingSettings;

        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyModernWindowChromeIfSupported(this, WorkingSettings.ThemeMode == AppThemeMode.Dark);

        PopulateDropdowns();
        LoadValuesToDropdowns();
        ApplyLanguage();
        BuildColorPickers();
        BuildFullDaySelectors();
        BuildOvertimeDaySelectors();
        _isInitializing = false;
    }

    private void ApplyLanguage()
    {
        Title = "SHIFT MAKER — Customize";
        BtnGitHubInfo.ToolTip = LocalizationService.T(Lang, "Bilgi & Sürüm Kontrolü", "Info & Version Check");

        TxtColorsHeader.Text = LocalizationService.T(Lang, "🎨 Shift Renkleri & Etiket İsimleri", "🎨 Shift Colors & Labels");
        TxtColorsHint.Text = LocalizationService.T(
            Lang,
            "Renk değiştirmek için aşağıdaki kutucuklara tıklayın (her biri için 40 renk paleti açılır).",
            "Click any box below to change its color (40-color palette opens for each).");
        TxtCustomNamesHint.Text = LocalizationService.T(Lang, "Etiket İsimleri (tümünü isteğe bağlı değiştirebilirsiniz):", "Label Names (all optional to customize):");
        TxtCustomHoursHeader.Text = LocalizationService.T(Lang, "Mesai Saatleri (00:00 – 23:45)", "Work Hours (00:00 – 23:45)");

        LblMorning.Text = LocalizationService.GetShiftLabel(ShiftType.Morning, Lang, false, WorkingSettings) + ":";
        LblMid.Text = LocalizationService.GetShiftLabel(ShiftType.Mid, Lang, false, WorkingSettings) + ":";
        LblEvening.Text = LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, false, WorkingSettings) + ":";
        LblNight.Text = LocalizationService.GetShiftLabel(ShiftType.Night, Lang, false, WorkingSettings) + ":";
        LblFull.Text = LocalizationService.GetShiftLabel(ShiftType.Full, Lang, false, WorkingSettings) + ":";
        LblOvertime.Text = LocalizationService.GetShiftLabel(ShiftType.Overtime, Lang, false, WorkingSettings) + ":";

        TxtFullHeader.Text = LocalizationService.T(Lang, "Full Kalma (İsteğe Bağlı)", "Full Shift (Optional)");
        BtnClearFull.Content = LocalizationService.T(Lang, "Tüm Full Seçimlerini Temizle", "Clear All Full Selections");
        TxtOvertimeHeader.Text = LocalizationService.T(Lang, "Mesai Ekle (İsteğe Bağlı)", "Overtime Shift (Optional)");
        BtnClearOvertime.Content = LocalizationService.T(Lang, "Tüm Mesai Seçimlerini Temizle", "Clear All Overtime Selections");

        TxtLeaveHeader.Text = LocalizationService.T(Lang, "İzin Kuralları & Toplu Seçim", "Leave Rules & Bulk Options");
        string lastDayName = WeekDateHelper.GetDayName(_weekStartDate, 6, Lang);
        ChkCustBulkLastDay.Content = LocalizationService.T(Lang, $"Toplu {lastDayName} İzni", $"Bulk {lastDayName} Leave");
        ChkCustNoLeave.Content = LocalizationService.T(Lang, "Bu hafta hiç izin verilmesin", "Disable leave for this week");
        ChkCustOverlap.Content = LocalizationService.T(Lang, "İzin günlerinin çakışmasına izin ver", "Allow leave day overlaps");
        LblRandomScope.Text = LocalizationService.T(Lang, "Rastgele İzin Kapsamı:", "Random Leave Scope:");

        CmbRandomScope.Items.Clear();
        string d0 = WeekDateHelper.GetDayName(_weekStartDate, 0, Lang);
        string d4 = WeekDateHelper.GetDayName(_weekStartDate, 4, Lang);
        string d5 = WeekDateHelper.GetDayName(_weekStartDate, 5, Lang);
        string d6 = WeekDateHelper.GetDayName(_weekStartDate, 6, Lang);
        CmbRandomScope.Items.Add(LocalizationService.T(Lang, $"İlk 5 Gün ({d0} - {d4})", $"First 5 Days ({d0} - {d4})"));
        CmbRandomScope.Items.Add(LocalizationService.T(Lang, $"İlk 6 Gün ({d0} - {d5})", $"First 6 Days ({d0} - {d5})"));
        CmbRandomScope.Items.Add(LocalizationService.T(Lang, $"Tüm Hafta ({d0} - {d6})", $"Full Week ({d0} - {d6})"));
        CmbRandomScope.SelectedIndex = Math.Clamp((int)WorkingSettings.RandomLeaveScope, 0, 2);

        TxtDistHeader.Text = LocalizationService.T(Lang, "Günlük Shift Sayıları", "Daily Shift Counts");
        LblDailyMorning.Text = LocalizationService.GetShiftLabel(ShiftType.Morning, Lang, false, WorkingSettings) + ":";
        LblDailyMid.Text = LocalizationService.GetShiftLabel(ShiftType.Mid, Lang, false, WorkingSettings) + ":";
        LblDailyEvening.Text = LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, false, WorkingSettings) + ":";
        LblDailyNight.Text = LocalizationService.GetShiftLabel(ShiftType.Night, Lang, false, WorkingSettings) + ":";
        LblDailyFull.Text = LocalizationService.GetShiftLabel(ShiftType.Full, Lang, false, WorkingSettings) + ":";
        LblDailyOvertime.Text = LocalizationService.GetShiftLabel(ShiftType.Overtime, Lang, false, WorkingSettings) + ":";
        LblMandatoryShift.Text = LocalizationService.T(Lang, "Günlük Zorunlu Vardiya (En Az 1):", "Daily Mandatory Shift (Min 1):");
        LblOverflowShift.Text = LocalizationService.T(Lang, "Kalan Personel:", "Remaining Staff:");
        RefreshMandatoryShiftCombo();
        RefreshOverflowShiftCombo();
        ChkTwoWorkerPreferEvening.Content = LocalizationService.T(
            Lang,
            "2 kişi kaldığında: 1 Sabahçı + 1 Akşamcı",
            "With 2 workers: 1 Morning + 1 Evening");

        TxtRulesHeader.Text = LocalizationService.T(Lang, "Shift Kuralları", "Schedule Rules");
        ChkRuleBeforeAfter.Content = LocalizationService.T(
            Lang,
            "İzin öncesi Sabahçı, izin sonrası Akşamcı",
            "Morning before leave, Evening after leave");
        ChkRuleFair.Content = LocalizationService.T(
            Lang,
            "Sabahçı + Ara Shift eşit dağıtılsın",
            "Balance Morning + Mid shifts equally");
        ChkRuleHistory.Content = LocalizationService.T(
            Lang,
            "Önceki 2 haftayla farklılık sağla",
            "Avoid repeating last 2 weeks");
        ChkRuleHistoryRelax.Content = LocalizationService.T(
            Lang,
            "Gerektiğinde önceki hafta koşulunu esnet",
            "Relax history check when constraints are tight");
        ChkAvoidNightToMorning.Content = LocalizationService.T(
            Lang,
            "Gececi vardiyası sonrası ertesi gün Sabahçı yazılmasın",
            "Avoid Morning shift the day after Night shift");
        LblMaxConsecMorning.Text = LocalizationService.T(Lang, "Üst üste max Sabahçı:", "Max consecutive Morning:");
        LblMaxConsecEvening.Text = LocalizationService.T(Lang, "Üst üste max Akşamcı:", "Max consecutive Evening:");
        RefreshConsecutiveCombos();

        TxtExportHeader.Text = LocalizationService.T(Lang, "Görsel Çıktı (PNG / JPG) & Tablo", "Image Export (PNG / JPG) & Table");
        LblExportFormat.Text = LocalizationService.T(Lang, "Görsel Formatı:", "Image Format:");
        ChkShowHours.Content = LocalizationService.T(Lang, "Hücre içinde mesai saatlerini göster", "Show shift hours inside cells");
        ChkShowSummary.Content = LocalizationService.T(Lang, "Sağda özet sütunlarını göster", "Show summary columns on the right");

        BtnResetDefaults.Content = LocalizationService.T(Lang, "Varsayılana Sıfırla", "Reset Defaults");
        BtnCancel.Content = LocalizationService.T(Lang, "İptal", "Cancel");
        BtnSave.Content = LocalizationService.T(Lang, "✓ Uygula", "✓ Apply");

        UpdateWorkHourLabelColors();
    }

    private void UpdateWorkHourLabelColors()
    {
        bool isDark = WorkingSettings.ThemeMode == AppThemeMode.Dark;
        Color GetLabelColor(string key, ShiftType st)
        {
            var preset = ShiftColorPalette.GetPreset(key, st);
            if (isDark) return preset.Fg;
            return Color.FromRgb(
                (byte)Math.Round(preset.Border.R * 0.65),
                (byte)Math.Round(preset.Border.G * 0.65),
                (byte)Math.Round(preset.Border.B * 0.65));
        }

        LblMorning.Foreground = new SolidColorBrush(GetLabelColor(WorkingSettings.MorningColorKey, ShiftType.Morning));
        LblMid.Foreground = new SolidColorBrush(GetLabelColor(WorkingSettings.MidColorKey, ShiftType.Mid));
        LblEvening.Foreground = new SolidColorBrush(GetLabelColor(WorkingSettings.EveningColorKey, ShiftType.Evening));
        LblNight.Foreground = new SolidColorBrush(GetLabelColor(WorkingSettings.NightColorKey, ShiftType.Night));
        LblFull.Foreground = new SolidColorBrush(GetLabelColor(WorkingSettings.FullColorKey, ShiftType.Full));
        LblOvertime.Foreground = new SolidColorBrush(GetLabelColor(WorkingSettings.OvertimeColorKey, ShiftType.Overtime));
    }

    private void BuildColorPickers()
    {
        ColorPickersGrid.Children.Clear();

        var shiftTypes = new[]
        {
            ShiftType.Morning,
            ShiftType.Mid,
            ShiftType.Evening,
            ShiftType.Night,
            ShiftType.Full,
            ShiftType.Overtime,
            ShiftType.Off,
            ShiftType.AnnualLeave,
            ShiftType.PaidLeave,
            ShiftType.UnpaidLeave
        };

        foreach (var st in shiftTypes)
        {
            var currentKey = ShiftColorPalette.GetKeyForShift(st, WorkingSettings);
            var activePreset = ShiftColorPalette.GetPreset(currentKey, st);
            bool isDark = WorkingSettings.ThemeMode == AppThemeMode.Dark;
            var (pillBg, pillBorder, pillFg) = ShiftColorPalette.GetThemeColors(activePreset, isDark);

            string title = st == ShiftType.AnnualLeave
                ? LocalizationService.T(Lang, "YILLIK İZİN", "ANNUAL LEAVE")
                : LocalizationService.GetShiftLabel(st, Lang, true, WorkingSettings);

            var pillBtn = new Border
            {
                Background = new SolidColorBrush(pillBg),
                BorderBrush = new SolidColorBrush(pillBorder),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6, 7, 6, 7),
                Margin = new Thickness(3),
                Cursor = Cursors.Hand,
                ToolTip = LocalizationService.T(Lang, "Renk seçmek için tıklayın", "Click to pick color")
            };

            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            stack.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(pillFg),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            stack.Children.Add(new TextBlock
            {
                Text = Lang == AppLanguage.En ? activePreset.NameEn : activePreset.NameTr,
                FontSize = 9.5,
                Foreground = new SolidColorBrush(pillFg),
                Opacity = 0.85,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 1, 0, 0)
            });

            pillBtn.Child = stack;

            var capturedType = st;
            pillBtn.MouseLeftButtonUp += (_, _) => OpenColorPaletteFor(capturedType, pillBtn);

            ColorPickersGrid.Children.Add(pillBtn);
        }
    }

    private void OpenColorPaletteFor(ShiftType targetType, FrameworkElement anchor)
    {
        ColorPaletteSwatchesGrid.Children.Clear();
        string currentKey = ShiftColorPalette.GetKeyForShift(targetType, WorkingSettings);

        foreach (var preset in ShiftColorPalette.Presets)
        {
            bool isSelected = string.Equals(preset.Key, currentKey, StringComparison.OrdinalIgnoreCase);

            var swatchBtn = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(preset.Bg),
                BorderBrush = isSelected
                    ? new SolidColorBrush(Colors.White)
                    : new SolidColorBrush(preset.Border),
                BorderThickness = new Thickness(isSelected ? 2.2 : 1.2),
                Margin = new Thickness(2.5),
                Cursor = Cursors.Hand,
                ToolTip = Lang == AppLanguage.En ? preset.NameEn : preset.NameTr
            };

            swatchBtn.Child = new Border
            {
                Width = 10,
                Height = 10,
                CornerRadius = new CornerRadius(5),
                Background = new SolidColorBrush(preset.Fg),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var capturedKey = preset.Key;
            swatchBtn.MouseLeftButtonUp += (_, _) =>
            {
                SetColorKey(targetType, capturedKey);
                ColorPalettePopup.IsOpen = false;
                BuildColorPickers();
                UpdateWorkHourLabelColors();
            };

            ColorPaletteSwatchesGrid.Children.Add(swatchBtn);
        }

        ColorPalettePopup.PlacementTarget = anchor;
        ColorPalettePopup.IsOpen = true;
    }

    private void SetColorKey(ShiftType st, string key)
    {
        switch (st)
        {
            case ShiftType.Morning: WorkingSettings.MorningColorKey = key; break;
            case ShiftType.Mid: WorkingSettings.MidColorKey = key; break;
            case ShiftType.Evening: WorkingSettings.EveningColorKey = key; break;
            case ShiftType.Night: WorkingSettings.NightColorKey = key; break;
            case ShiftType.Full: WorkingSettings.FullColorKey = key; break;
            case ShiftType.Overtime: WorkingSettings.OvertimeColorKey = key; break;
            case ShiftType.Off: WorkingSettings.OffColorKey = key; break;
            case ShiftType.AnnualLeave: WorkingSettings.AnnualLeaveColorKey = key; break;
            case ShiftType.PaidLeave: WorkingSettings.PaidLeaveColorKey = key; break;
            case ShiftType.UnpaidLeave: WorkingSettings.UnpaidLeaveColorKey = key; break;
        }
    }

    private void PopulateDropdowns()
    {
        var hourItems = WeekDateHelper.AllHours.Select(h => $"{h:00}").ToList();
        var minItems = WeekDateHelper.ValidMinutes.Select(m => $"{m:00}").ToList();

        foreach (var cmb in new[]
                 {
                     CmbMorningStartH, CmbMorningEndH, CmbMidStartH, CmbMidEndH,
                     CmbEveningStartH, CmbEveningEndH, CmbNightStartH, CmbNightEndH,
                     CmbFullStartH, CmbFullEndH, CmbOvertimeStartH, CmbOvertimeEndH
                 })
            cmb.ItemsSource = hourItems;

        foreach (var cmb in new[]
                 {
                     CmbMorningStartM, CmbMorningEndM, CmbMidStartM, CmbMidEndM,
                     CmbEveningStartM, CmbEveningEndM, CmbNightStartM, CmbNightEndM,
                     CmbFullStartM, CmbFullEndM, CmbOvertimeStartM, CmbOvertimeEndM
                 })
            cmb.ItemsSource = minItems;

        int teamCount = Math.Clamp(_people.Count, 3, 50);
        var countList = Enumerable.Range(0, teamCount + 1).ToList();

        CmbDailyMorning.ItemsSource = countList;
        CmbDailyMid.ItemsSource = countList;
        CmbDailyEvening.ItemsSource = countList;
        CmbDailyNight.ItemsSource = countList;
        CmbDailyFull.ItemsSource = countList;
        CmbDailyOvertime.ItemsSource = countList;
    }

    private void RefreshOverflowShiftCombo()
    {
        if (CmbOverflowShift == null) return;
        bool prev = _isInitializing;
        _isInitializing = true;

        var types = new[] { ShiftType.Evening, ShiftType.Mid, ShiftType.Morning, ShiftType.Night, ShiftType.Overtime };
        CmbOverflowShift.Items.Clear();
        int selIdx = 0;
        for (int i = 0; i < types.Length; i++)
        {
            CmbOverflowShift.Items.Add(LocalizationService.GetShiftLabel(types[i], Lang, false, WorkingSettings));
            if (types[i] == WorkingSettings.OverflowShiftType)
                selIdx = i;
        }
        CmbOverflowShift.SelectedIndex = selIdx;
        _isInitializing = prev;
    }

    private void RefreshConsecutiveCombos()
    {
        if (CmbMaxConsecMorning == null || CmbMaxConsecEvening == null) return;
        bool prev = _isInitializing;
        _isInitializing = true;

        string unlimited = LocalizationService.T(Lang, "Sınırsız", "Unlimited");
        string dayWord = LocalizationService.T(Lang, "gün", "days");
        var options = new[] { unlimited, $"2 {dayWord}", $"3 {dayWord}", $"4 {dayWord}", $"5 {dayWord}" };

        CmbMaxConsecMorning.ItemsSource = options;
        CmbMaxConsecEvening.ItemsSource = options;

        CmbMaxConsecMorning.SelectedIndex = WorkingSettings.MaxConsecutiveMorning switch
        {
            2 => 1,
            3 => 2,
            4 => 3,
            5 => 4,
            _ => 0
        };
        CmbMaxConsecEvening.SelectedIndex = WorkingSettings.MaxConsecutiveEvening switch
        {
            2 => 1,
            3 => 2,
            4 => 3,
            5 => 4,
            _ => 0
        };

        _isInitializing = prev;
    }

    private void RefreshMandatoryShiftCombo()
    {
        if (CmbMandatoryShift == null) return;
        bool prev = _isInitializing;
        _isInitializing = true;

        var types = new[] { ShiftType.Morning, ShiftType.Mid, ShiftType.Evening, ShiftType.Night, ShiftType.Full };
        CmbMandatoryShift.Items.Clear();
        int selIdx = 0;
        for (int i = 0; i < types.Length; i++)
        {
            CmbMandatoryShift.Items.Add(LocalizationService.GetShiftLabel(types[i], Lang, false, WorkingSettings));
            if (types[i] == WorkingSettings.MandatoryShiftType)
                selIdx = i;
        }
        CmbMandatoryShift.SelectedIndex = selIdx;
        _isInitializing = prev;
    }

    private void LoadValuesToDropdowns()
    {
        SetTimeCombo(WorkingSettings.MorningTime, CmbMorningStartH, CmbMorningStartM, CmbMorningEndH, CmbMorningEndM);
        SetTimeCombo(WorkingSettings.MidTime, CmbMidStartH, CmbMidStartM, CmbMidEndH, CmbMidEndM);
        SetTimeCombo(WorkingSettings.EveningTime, CmbEveningStartH, CmbEveningStartM, CmbEveningEndH, CmbEveningEndM);
        SetTimeCombo(WorkingSettings.NightTime, CmbNightStartH, CmbNightStartM, CmbNightEndH, CmbNightEndM);
        SetTimeCombo(WorkingSettings.FullTime, CmbFullStartH, CmbFullStartM, CmbFullEndH, CmbFullEndM);
        SetTimeCombo(WorkingSettings.OvertimeTime, CmbOvertimeStartH, CmbOvertimeStartM, CmbOvertimeEndH, CmbOvertimeEndM);

        TxtCustomMorning.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomMorningLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.Morning, Lang, true)
            : WorkingSettings.CustomMorningLabel;
        TxtCustomMid.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomMidLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.Mid, Lang, true)
            : WorkingSettings.CustomMidLabel;
        TxtCustomEvening.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomEveningLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, true)
            : WorkingSettings.CustomEveningLabel;
        TxtCustomNight.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomNightLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.Night, Lang, true)
            : WorkingSettings.CustomNightLabel;
        TxtCustomFull.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomFullLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.Full, Lang, true)
            : WorkingSettings.CustomFullLabel;
        TxtCustomOvertime.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomOvertimeLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.Overtime, Lang, true)
            : WorkingSettings.CustomOvertimeLabel;
        TxtCustomOff.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomOffLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.Off, Lang, true)
            : WorkingSettings.CustomOffLabel;
        TxtCustomAnnual.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomAnnualLeaveLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.AnnualLeave, Lang, true)
            : WorkingSettings.CustomAnnualLeaveLabel;
        TxtCustomPaid.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomPaidLeaveLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.PaidLeave, Lang, true)
            : WorkingSettings.CustomPaidLeaveLabel;
        TxtCustomUnpaid.Text = string.IsNullOrWhiteSpace(WorkingSettings.CustomUnpaidLeaveLabel)
            ? LocalizationService.GetShiftLabel(ShiftType.UnpaidLeave, Lang, true)
            : WorkingSettings.CustomUnpaidLeaveLabel;

        int teamCount = Math.Clamp(_people.Count, 3, 50);
        WorkingSettings.DailyMorningCount = Math.Clamp(WorkingSettings.DailyMorningCount, 0, teamCount);
        WorkingSettings.DailyMidCount = Math.Clamp(WorkingSettings.DailyMidCount, 0, teamCount);
        WorkingSettings.DailyEveningCount = Math.Clamp(WorkingSettings.DailyEveningCount, 0, teamCount);
        WorkingSettings.DailyNightCount = Math.Clamp(WorkingSettings.DailyNightCount, 0, teamCount);
        WorkingSettings.DailyFullCount = Math.Clamp(WorkingSettings.DailyFullCount, 0, teamCount);
        WorkingSettings.DailyOvertimeCount = Math.Clamp(WorkingSettings.DailyOvertimeCount, 0, teamCount);

        CmbDailyMorning.SelectedItem = WorkingSettings.DailyMorningCount;
        CmbDailyMid.SelectedItem = WorkingSettings.DailyMidCount;
        CmbDailyEvening.SelectedItem = WorkingSettings.DailyEveningCount;
        CmbDailyNight.SelectedItem = WorkingSettings.DailyNightCount;
        CmbDailyFull.SelectedItem = WorkingSettings.DailyFullCount;
        CmbDailyOvertime.SelectedItem = WorkingSettings.DailyOvertimeCount;
        RefreshMandatoryShiftCombo();
        RefreshOverflowShiftCombo();
        RefreshConsecutiveCombos();
        CmbExportFormat.SelectedIndex = (int)WorkingSettings.ExportFormat;
    }

    private void BuildFullDaySelectors()
    {
        WorkingSettings.FullPersonIdsByDay = CustomizationSettings.NormalizeMultiDayLists(WorkingSettings.FullPersonIdsByDay);
        BuildMultiDaySelectors(FullDaysPanel, WorkingSettings.FullPersonIdsByDay, LocalizationService.T(Lang, "— Full Yok —", "— None —"));
    }

    private void BuildOvertimeDaySelectors()
    {
        WorkingSettings.OvertimePersonIdsByDay = CustomizationSettings.NormalizeMultiDayLists(WorkingSettings.OvertimePersonIdsByDay);
        BuildMultiDaySelectors(OvertimeDaysPanel, WorkingSettings.OvertimePersonIdsByDay, LocalizationService.T(Lang, "— Mesai Yok —", "— None —"));
    }

    private void BuildMultiDaySelectors(StackPanel targetPanel, List<List<string>> selectedByDay, string emptyLabel)
    {
        targetPanel.Children.Clear();

        for (int d = 0; d < 7; d++)
        {
            int dayIndex = d;
            var rowGrid = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(105) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var dayText = new TextBlock
            {
                Text = $"{WeekDateHelper.GetDayName(_weekStartDate, dayIndex, Lang)}:",
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            dayText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            Grid.SetColumn(dayText, 0);
            rowGrid.Children.Add(dayText);

            var btn = new Button
            {
                Height = 29,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(10, 4, 10, 4),
                Style = (Style)FindResource("SecondaryButton"),
                Content = FormatSelectedPeopleSummary(selectedByDay[dayIndex], emptyLabel)
            };

            btn.Click += (_, _) =>
            {
                var popup = new System.Windows.Controls.Primitives.Popup
                {
                    PlacementTarget = btn,
                    Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
                    VerticalOffset = 4,
                    StaysOpen = false,
                    AllowsTransparency = true
                };

                var card = new Border
                {
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(9),
                    Padding = new Thickness(10, 8, 10, 8),
                    MinWidth = Math.Max(200, btn.ActualWidth)
                };
                card.SetResourceReference(Border.BackgroundProperty, "CardBgBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");

                var listStack = new StackPanel();
                foreach (var p in _people)
                {
                    string pName = string.IsNullOrWhiteSpace(p.Name)
                        ? LocalizationService.T(Lang, "(İsimsiz)", "(Unnamed)")
                        : p.Name.Trim();
                    var chk = new CheckBox
                    {
                        Content = pName,
                        IsChecked = selectedByDay[dayIndex].Contains(p.Id),
                        Margin = new Thickness(0, 2, 0, 3)
                    };
                    string capturedId = p.Id;
                    chk.Checked += (_, _) =>
                    {
                        if (!selectedByDay[dayIndex].Contains(capturedId))
                            selectedByDay[dayIndex].Add(capturedId);
                        btn.Content = FormatSelectedPeopleSummary(selectedByDay[dayIndex], emptyLabel);
                    };
                    chk.Unchecked += (_, _) =>
                    {
                        selectedByDay[dayIndex].Remove(capturedId);
                        btn.Content = FormatSelectedPeopleSummary(selectedByDay[dayIndex], emptyLabel);
                    };
                    listStack.Children.Add(chk);
                }

                card.Child = new ScrollViewer { MaxHeight = 210, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = listStack };
                popup.Child = card;
                popup.IsOpen = true;
            };

            Grid.SetColumn(btn, 1);
            rowGrid.Children.Add(btn);
            targetPanel.Children.Add(rowGrid);
        }
    }

    private string FormatSelectedPeopleSummary(List<string> ids, string emptyLabel)
    {
        if (ids == null || ids.Count == 0) return emptyLabel;
        var names = ids
            .Select(id => _people.FirstOrDefault(p => p.Id == id)?.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n!.Trim())
            .ToList();
        if (names.Count == 0) return emptyLabel;
        if (names.Count <= 2) return string.Join(", ", names);
        return LocalizationService.T(Lang, $"{names.Count} kişi: {names[0]}, {names[1]}...", $"{names.Count} staff: {names[0]}, {names[1]}...");
    }

    private void SectionToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing) return;
        SectionsStack.InvalidateMeasure();
        MainScroll.InvalidateMeasure();
        UpdateLayout();
    }

    private static void SetTimeCombo(ShiftTimeRange tr, ComboBox sh, ComboBox sm, ComboBox eh, ComboBox em)
    {
        sh.SelectedItem = $"{Math.Clamp(tr.StartHour, 0, 23):00}";
        sm.SelectedItem = $"{NormalizeMinute(tr.StartMinute):00}";
        eh.SelectedItem = $"{Math.Clamp(tr.EndHour, 0, 23):00}";
        em.SelectedItem = $"{NormalizeMinute(tr.EndMinute):00}";
    }

    private static int NormalizeMinute(int m) =>
        WeekDateHelper.ValidMinutes.Contains(m) ? m : 0;

    private static void ReadTimeCombo(ShiftTimeRange tr, ComboBox sh, ComboBox sm, ComboBox eh, ComboBox em)
    {
        if (sh.SelectedItem is string s1 && int.TryParse(s1, out int v1)) tr.StartHour = v1;
        if (sm.SelectedItem is string s2 && int.TryParse(s2, out int v2)) tr.StartMinute = v2;
        if (eh.SelectedItem is string s3 && int.TryParse(s3, out int v3)) tr.EndHour = v3;
        if (em.SelectedItem is string s4 && int.TryParse(s4, out int v4)) tr.EndMinute = v4;
    }

    private void AnyTimeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        ReadTimeCombo(WorkingSettings.MorningTime, CmbMorningStartH, CmbMorningStartM, CmbMorningEndH, CmbMorningEndM);
        ReadTimeCombo(WorkingSettings.MidTime, CmbMidStartH, CmbMidStartM, CmbMidEndH, CmbMidEndM);
        ReadTimeCombo(WorkingSettings.EveningTime, CmbEveningStartH, CmbEveningStartM, CmbEveningEndH, CmbEveningEndM);
        ReadTimeCombo(WorkingSettings.NightTime, CmbNightStartH, CmbNightStartM, CmbNightEndH, CmbNightEndM);
        ReadTimeCombo(WorkingSettings.FullTime, CmbFullStartH, CmbFullStartM, CmbFullEndH, CmbFullEndM);
        ReadTimeCombo(WorkingSettings.OvertimeTime, CmbOvertimeStartH, CmbOvertimeStartM, CmbOvertimeEndH, CmbOvertimeEndM);
    }

    private void CustomLabel_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isInitializing) return;

        string mDef = LocalizationService.GetShiftLabel(ShiftType.Morning, Lang, true);
        string midDef = LocalizationService.GetShiftLabel(ShiftType.Mid, Lang, true);
        string eDef = LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, true);
        string nDef = LocalizationService.GetShiftLabel(ShiftType.Night, Lang, true);
        string fDef = LocalizationService.GetShiftLabel(ShiftType.Full, Lang, true);

        string mVal = TxtCustomMorning.Text.Trim();
        string midVal = TxtCustomMid.Text.Trim();
        string eVal = TxtCustomEvening.Text.Trim();
        string nVal = TxtCustomNight.Text.Trim();
        string fVal = TxtCustomFull.Text.Trim();
        string otVal = TxtCustomOvertime.Text.Trim();
        string offVal = TxtCustomOff.Text.Trim();
        string annVal = TxtCustomAnnual.Text.Trim();
        string paidVal = TxtCustomPaid.Text.Trim();
        string unpVal = TxtCustomUnpaid.Text.Trim();

        WorkingSettings.CustomMorningLabel = string.Equals(mVal, mDef, StringComparison.OrdinalIgnoreCase) ? string.Empty : mVal;
        WorkingSettings.CustomMidLabel = string.Equals(midVal, midDef, StringComparison.OrdinalIgnoreCase) ? string.Empty : midVal;
        WorkingSettings.CustomEveningLabel = string.Equals(eVal, eDef, StringComparison.OrdinalIgnoreCase) ? string.Empty : eVal;
        WorkingSettings.CustomNightLabel = string.Equals(nVal, nDef, StringComparison.OrdinalIgnoreCase) ? string.Empty : nVal;
        WorkingSettings.CustomFullLabel = string.Equals(fVal, fDef, StringComparison.OrdinalIgnoreCase) ? string.Empty : fVal;
        WorkingSettings.CustomOvertimeLabel = string.Equals(otVal, LocalizationService.GetShiftLabel(ShiftType.Overtime, Lang, true), StringComparison.OrdinalIgnoreCase) ? string.Empty : otVal;
        WorkingSettings.CustomOffLabel = string.Equals(offVal, LocalizationService.GetShiftLabel(ShiftType.Off, Lang, true), StringComparison.OrdinalIgnoreCase) ? string.Empty : offVal;
        WorkingSettings.CustomAnnualLeaveLabel = string.Equals(annVal, LocalizationService.GetShiftLabel(ShiftType.AnnualLeave, Lang, true), StringComparison.OrdinalIgnoreCase) ? string.Empty : annVal;
        WorkingSettings.CustomPaidLeaveLabel = string.Equals(paidVal, LocalizationService.GetShiftLabel(ShiftType.PaidLeave, Lang, true), StringComparison.OrdinalIgnoreCase) ? string.Empty : paidVal;
        WorkingSettings.CustomUnpaidLeaveLabel = string.Equals(unpVal, LocalizationService.GetShiftLabel(ShiftType.UnpaidLeave, Lang, true), StringComparison.OrdinalIgnoreCase) ? string.Empty : unpVal;

        BuildColorPickers();
        RefreshMandatoryShiftCombo();
        RefreshOverflowShiftCombo();
        LblMorning.Text = LocalizationService.GetShiftLabel(ShiftType.Morning, Lang, false, WorkingSettings) + ":";
        LblMid.Text = LocalizationService.GetShiftLabel(ShiftType.Mid, Lang, false, WorkingSettings) + ":";
        LblEvening.Text = LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, false, WorkingSettings) + ":";
        LblNight.Text = LocalizationService.GetShiftLabel(ShiftType.Night, Lang, false, WorkingSettings) + ":";
        LblFull.Text = LocalizationService.GetShiftLabel(ShiftType.Full, Lang, false, WorkingSettings) + ":";
        LblOvertime.Text = LocalizationService.GetShiftLabel(ShiftType.Overtime, Lang, false, WorkingSettings) + ":";
        LblDailyMorning.Text = LblMorning.Text;
        LblDailyMid.Text = LblMid.Text;
        LblDailyEvening.Text = LblEvening.Text;
        LblDailyNight.Text = LblNight.Text;
        LblDailyFull.Text = LblFull.Text;
        LblDailyOvertime.Text = LblOvertime.Text;
    }

    private void CmbRandomScope_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (CmbRandomScope.SelectedIndex >= 0)
            WorkingSettings.RandomLeaveScope = (RandomLeaveScope)CmbRandomScope.SelectedIndex;
    }

    private void CmbDailyCountChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (CmbDailyMorning.SelectedItem is int m) WorkingSettings.DailyMorningCount = m;
        if (CmbDailyMid.SelectedItem is int mid) WorkingSettings.DailyMidCount = mid;
        if (CmbDailyEvening.SelectedItem is int ev) WorkingSettings.DailyEveningCount = ev;
        if (CmbDailyNight.SelectedItem is int ng) WorkingSettings.DailyNightCount = ng;
        if (CmbDailyFull.SelectedItem is int fl) WorkingSettings.DailyFullCount = fl;
        if (CmbDailyOvertime.SelectedItem is int ot) WorkingSettings.DailyOvertimeCount = ot;
    }

    private void CmbMandatoryShift_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || CmbMandatoryShift.SelectedIndex < 0) return;
        var types = new[] { ShiftType.Morning, ShiftType.Mid, ShiftType.Evening, ShiftType.Night, ShiftType.Full };
        WorkingSettings.MandatoryShiftType = types[Math.Clamp(CmbMandatoryShift.SelectedIndex, 0, types.Length - 1)];
    }

    private void CmbOverflowShift_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || CmbOverflowShift.SelectedIndex < 0) return;
        var types = new[] { ShiftType.Evening, ShiftType.Mid, ShiftType.Morning, ShiftType.Night, ShiftType.Overtime };
        WorkingSettings.OverflowShiftType = types[Math.Clamp(CmbOverflowShift.SelectedIndex, 0, types.Length - 1)];
    }

    private void CmbConsecChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        WorkingSettings.MaxConsecutiveMorning = CmbMaxConsecMorning.SelectedIndex switch { 1 => 2, 2 => 3, 3 => 4, 4 => 5, _ => 0 };
        WorkingSettings.MaxConsecutiveEvening = CmbMaxConsecEvening.SelectedIndex switch { 1 => 2, 2 => 3, 3 => 4, 4 => 5, _ => 0 };
    }

    private void CmbExportFormat_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing) return;
        if (CmbExportFormat.SelectedIndex >= 0)
            WorkingSettings.ExportFormat = (ImageExportFormat)CmbExportFormat.SelectedIndex;
    }

    private void BtnClearFullSelections_Click(object sender, RoutedEventArgs e)
    {
        WorkingSettings.FullPersonIdByDay = CustomizationSettings.NormalizeFullList(null);
        WorkingSettings.FullPersonIdsByDay = CustomizationSettings.CreateEmptyDayPersonLists();
        _isInitializing = true;
        BuildFullDaySelectors();
        _isInitializing = false;
    }

    private void BtnClearOvertimeSelections_Click(object sender, RoutedEventArgs e)
    {
        WorkingSettings.OvertimePersonIdsByDay = CustomizationSettings.CreateEmptyDayPersonLists();
        _isInitializing = true;
        BuildOvertimeDaySelectors();
        _isInitializing = false;
    }

    private void BtnResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        var currentLang = WorkingSettings.Language;
        var currentTheme = WorkingSettings.ThemeMode;
        _isInitializing = true;
        WorkingSettings = new CustomizationSettings
        {
            ThemeMode = currentTheme,
            Language = currentLang
        };
        DataContext = WorkingSettings;
        LoadValuesToDropdowns();
        ApplyLanguage();
        BuildColorPickers();
        BuildFullDaySelectors();
        BuildOvertimeDaySelectors();
        _isInitializing = false;
        SectionsStack.InvalidateMeasure();
        UpdateLayout();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void BtnGitHubInfo_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new InfoWindow(Lang, _latestUpdateCheck) { Owner = this };
        dlg.ShowDialog();
        if (dlg.LatestResult != null)
            _latestUpdateCheck = dlg.LatestResult;
    }
}
