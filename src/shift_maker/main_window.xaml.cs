// made by c4brky
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using ShiftMaker.Helpers;
using ShiftMaker.Models;
using ShiftMaker.Services;
using ShiftMaker.Views;

namespace ShiftMaker;

public partial class MainWindow : Window
{
    private readonly PersistenceService _persistence = new();
    private readonly ShiftGeneratorService _generator = new();
    private readonly ImageExportService _exporter = new();
    private readonly SignatureFormPdfService _signaturePdfService = new();
    private readonly DispatcherTimer _autoSaveTimer;

    private AppState _state = new();
    private List<WeeklySchedule> _history = new();
    private bool _isLoadingUi = true;
    private bool _isGiftOpen = false;
    private UpdateCheckResult? _latestUpdateCheck;

    private AppLanguage Lang => _state.Settings.Language;

    private class FullDayOption
    {
        public string? PersonId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public override string ToString() => DisplayName;
    }

    public MainWindow()
    {
        InitializeComponent();

        _autoSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _autoSaveTimer.Tick += (_, _) =>
        {
            _autoSaveTimer.Stop();
            PerformAutoSave();
        };

        _state = _persistence.LoadOrCreateDefaultState();
        ApplyTheme(_state.Settings.ThemeMode);

        WindowsThemeHelper.ApplySavedOrDefaultWindowBounds(
            this,
            _state.HasSavedWindowBounds,
            _state.WindowLeft,
            _state.WindowTop,
            _state.WindowWidth,
            _state.WindowHeight,
            _state.IsWindowMaximized,
            0.90);

        SourceInitialized += (_, _) =>
        {
            WindowsThemeHelper.ApplyModernWindowChromeIfSupported(this, _state.Settings.ThemeMode == AppThemeMode.Dark);
            if (!_state.HasSavedWindowBounds)
            {
                WindowsThemeHelper.ApplyResponsiveStartupBounds(this, 0.90);
            }
        };
        SizeChanged += MainWindow_GeometryChanged;
        LocationChanged += MainWindow_GeometryChanged;
        StateChanged += MainWindow_GeometryChanged;
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _isLoadingUi = true;

        PopulateMainHourDropdowns();
        _history = _persistence.LoadHistory();

        DateTime suggestedWeekStart = WeekDateHelper.GetSuggestedWeekStart();
        _state.TargetStartDate = suggestedWeekStart;
        _state.HasUserSelectedDate = false;
        if (_state.CurrentSchedule != null && _state.CurrentSchedule.WeekStartDate.Date != suggestedWeekStart)
        {
            _state.CurrentSchedule = null;
        }

        UpdateLegendPillColors();
        SyncUiFromState();
        _isLoadingUi = false;

        ApplyLanguage();
        RefreshDynamicStatusAndRules();
        RenderShiftTable();
        RenderHistoryList();

        _ = CheckForUpdatesOnStartupAsync();

        if (!_state.HasUserChosenSaveFolder)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(PromptFirstRunSaveFolder));
        }
    }

    private async System.Threading.Tasks.Task CheckForUpdatesOnStartupAsync()
    {
        _latestUpdateCheck = await UpdateCheckService.CheckLatestVersionAsync();
        UpdateInfoButtonVisual();

        if (_latestUpdateCheck?.IsUpdateAvailable == true)
        {
            string msg = LocalizationService.T(
                Lang,
                "Yazılımınız güncel değil! Yeni bir sürüm yayınlandı.\n\nŞu adımları izleyerek güncel programı indirebilirsiniz:\n1. Sağ alttaki 'Hemen Güncelini İndir' butonuna tıklayın.\n2. Tarayıcıdan indirilen shiftmaker.exe dosyasını mevcut dosyanın üzerine kaydedin.",
                "Your software is out of date! A new version has been released.\n\nFollow these steps to download the latest version:\n1. Click 'Download Latest' at the bottom right.\n2. Replace your current shiftmaker.exe with the downloaded file.");

            string highlight = LocalizationService.T(
                Lang,
                $"Mevcut Sürüm: {_latestUpdateCheck.CurrentVersionText}   →   Yeni Sürüm: {_latestUpdateCheck.LatestVersionText}",
                $"Current Version: {_latestUpdateCheck.CurrentVersionText}   →   Latest Version: {_latestUpdateCheck.LatestVersionText}");

            bool downloadNow = AppDialogWindow.ShowConfirm(
                this,
                LocalizationService.T(Lang, "Güncelleme Mevcut", "Update Available"),
                msg,
                LocalizationService.T(Lang, "⬇ Hemen Güncelini İndir", "⬇ Download Latest"),
                LocalizationService.T(Lang, "Daha Sonra", "Later"),
                AppDialogKind.Update,
                LocalizationService.T(Lang, "SHIFT MAKER — Yeni Sürüm Hazır", "SHIFT MAKER — New Version Ready"),
                highlight);

            if (downloadNow)
            {
                OpenFileWithShell(UpdateCheckService.DirectDownloadUrl);
            }
        }
    }

    private void UpdateInfoButtonVisual()
    {
        BtnInfo.ApplyTemplate();
        if (BtnInfo.Template?.FindName("TxtInfoLabel", BtnInfo) is TextBlock lbl)
        {
            lbl.Text = LocalizationService.T(Lang, "BİLGİ", "INFO");
        }
        if (BtnInfo.Template?.FindName("InfoDot", BtnInfo) is System.Windows.Shapes.Ellipse dot)
        {
            bool hasUpdate = _latestUpdateCheck?.IsUpdateAvailable == true;
            dot.Visibility = hasUpdate ? Visibility.Visible : Visibility.Collapsed;
            if (hasUpdate)
            {
                var blink = new DoubleAnimation
                {
                    From = 1.0,
                    To = 0.15,
                    Duration = TimeSpan.FromMilliseconds(600),
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever
                };
                dot.BeginAnimation(OpacityProperty, blink);
            }
            else
            {
                dot.BeginAnimation(OpacityProperty, null);
                dot.Opacity = 1.0;
            }
        }

        if (_latestUpdateCheck?.IsUpdateAvailable == true)
        {
            BtnInfo.ToolTip = LocalizationService.T(
                Lang,
                $"Yeni sürüm mevcut: {_latestUpdateCheck.LatestVersionText} (Mevcut: {_latestUpdateCheck.CurrentVersionText})",
                $"New update available: {_latestUpdateCheck.LatestVersionText} (Current: {_latestUpdateCheck.CurrentVersionText})");
        }
        else
        {
            BtnInfo.ToolTip = LocalizationService.T(Lang, "SHIFT MAKER — Bilgi & Sürüm Kontrolü", "SHIFT MAKER — Info & Version Check");
        }
    }

    private void BtnInfo_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new InfoWindow(Lang, _latestUpdateCheck) { Owner = this };
        dlg.ShowDialog();
        if (dlg.LatestResult != null)
        {
            _latestUpdateCheck = dlg.LatestResult;
            UpdateInfoButtonVisual();
        }
    }

    private void PromptFirstRunSaveFolder()
    {
        bool chooseNow = AppDialogWindow.ShowConfirm(
            this,
            "SHIFT MAKER",
            LocalizationService.T(Lang,
                "Hoş geldiniz!\n\nOluşturulacak shift görsellerinin (PNG / JPG) kaydedileceği klasörü şimdi seçebilirsiniz.",
                "Welcome!\n\nYou can now choose the folder where exported shift images (PNG / JPG) will be saved."),
            LocalizationService.T(Lang, "📁 Kayıt Konumu Seç", "📁 Select Save Folder"),
            LocalizationService.T(Lang, "Daha Sonra", "Later"),
            AppDialogKind.Info);

        if (chooseNow && PromptAndSelectSaveFolder())
        {
            _state.HasUserChosenSaveFolder = true;
            UpdateSaveFolderUi();
            PerformAutoSave();
        }
    }

    private void MainWindow_GeometryChanged(object? sender, EventArgs e)
    {
        if (_isLoadingUi || !IsLoaded) return;
        CaptureCurrentWindowBounds();
        ScheduleAutoSave();
    }

    private void CaptureCurrentWindowBounds()
    {
        if (WindowState == WindowState.Maximized)
        {
            _state.IsWindowMaximized = true;
            var rb = RestoreBounds;
            if (!rb.IsEmpty && rb.Width >= 720 && rb.Height >= 500 &&
                !double.IsNaN(rb.Left) && !double.IsInfinity(rb.Left) &&
                !double.IsNaN(rb.Top) && !double.IsInfinity(rb.Top))
            {
                _state.WindowLeft = rb.Left;
                _state.WindowTop = rb.Top;
                _state.WindowWidth = rb.Width;
                _state.WindowHeight = rb.Height;
            }
            _state.HasSavedWindowBounds = true;
        }
        else if (WindowState == WindowState.Normal)
        {
            _state.IsWindowMaximized = false;
            if (Width >= 720 && Height >= 500 &&
                !double.IsNaN(Left) && !double.IsInfinity(Left) &&
                !double.IsNaN(Top) && !double.IsInfinity(Top))
            {
                _state.WindowLeft = Left;
                _state.WindowTop = Top;
                _state.WindowWidth = Width;
                _state.WindowHeight = Height;
                _state.HasSavedWindowBounds = true;
            }
        }
        else if (WindowState == WindowState.Minimized)
        {
            var rb = RestoreBounds;
            if (!rb.IsEmpty && rb.Width >= 720 && rb.Height >= 500 &&
                !double.IsNaN(rb.Left) && !double.IsInfinity(rb.Left) &&
                !double.IsNaN(rb.Top) && !double.IsInfinity(rb.Top))
            {
                _state.WindowLeft = rb.Left;
                _state.WindowTop = rb.Top;
                _state.WindowWidth = rb.Width;
                _state.WindowHeight = rb.Height;
                _state.HasSavedWindowBounds = true;
            }
        }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        CaptureCurrentWindowBounds();
        _autoSaveTimer.Stop();
        PerformAutoSave();
    }

    private void ApplyLanguage()
    {
        bool prevLoading = _isLoadingUi;
        _isLoadingUi = true;

        BtnLanguage.Content = Lang == AppLanguage.En ? "EN" : "TR";
        BtnLanguage.ToolTip = LocalizationService.T(Lang, "Dil: TR / EN", "Language: TR / EN");
        UpdateThemeButtonUi();

        UpdateInfoButtonVisual();
        UpdateSaveFolderUi();
        UpdateDateRangeToggleUi();
        BtnOpenFolder.Content = LocalizationService.T(Lang, "Aç", "Open");
        BtnOpenFolder.ToolTip = LocalizationService.T(Lang, "Kayıt klasörünü aç", "Open save folder");
        TxtManualEditHint.Text = LocalizationService.T(
            Lang,
            "✏ Elle düzenleyebilirsiniz",
            "✏ Click cells to edit");

        TabPlanner.Content = LocalizationService.T(Lang, "📋 Planlayıcı", "📋 Planner");
        UpdateHistoryTabTitle();

        BtnPrevWeek.ToolTip = LocalizationService.T(Lang, "Önceki Hafta", "Previous Week");
        BtnNextWeek.ToolTip = LocalizationService.T(Lang, "Sonraki Hafta", "Next Week");
        DpStartDate.ToolTip = LocalizationService.T(Lang, "Başlangıç Tarihi", "Start Date");
        DpEndDate.ToolTip = LocalizationService.T(Lang, "Bitiş Tarihi", "End Date");
        var pickerLang = XmlLanguage.GetLanguage(Lang == AppLanguage.En ? "en-US" : "tr-TR");
        DpStartDate.Language = pickerLang;
        DpEndDate.Language = pickerLang;

        BtnCustomize.Content = LocalizationService.T(Lang, "⚙ ÖZELLEŞTİR", "⚙ CUSTOMIZE");
        BtnGenerate.Content = LocalizationService.T(Lang, "✨ OLUŞTUR", "✨ GENERATE");

        SubTabTeam.Content = LocalizationService.T(Lang, "👥 Ekip & İzinler", "👥 Team & Leave");
        SubTabHoursFull.Content = LocalizationService.T(Lang, "⏰ Mesai Saatleri", "⏰ Work Hours");

        TxtStaffListTitle.Text = LocalizationService.T(Lang, "Personel Listesi (3–50)", "Staff List (3–50)");
        BtnAddPerson.Content = LocalizationService.T(Lang, "+ Kişi Ekle", "+ Add Staff");

        TxtBulkLeaveHeader.Text = LocalizationService.T(Lang, "Toplu İzin & Kapsam", "Bulk Leave & Scope");
        string lastDayName = WeekDateHelper.GetDayName(_state.TargetStartDate, 6, Lang);
        ChkBulkLastDay.Content = LocalizationService.T(Lang, $"Toplu {lastDayName} İzni", $"Bulk {lastDayName} Leave");
        ChkNoLeaveAll.Content = LocalizationService.T(Lang, "İzinleri Kapat", "Disable All Leave");
        BtnAllRandomLeave.Content = LocalizationService.T(Lang, "Herkes Rastgele", "All Random");

        RefreshLeaveScopeComboItems();

        TxtWorkHoursHeader.Text = LocalizationService.T(Lang, "Mesai Saatleri (00–23)", "Work Hours (00–23)");
        LblMainMorning.Text = LocalizationService.GetShiftLabel(ShiftType.Morning, Lang, false, _state.Settings);
        LblMainMid.Text = LocalizationService.GetShiftLabel(ShiftType.Mid, Lang, false, _state.Settings);
        LblMainEvening.Text = LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, false, _state.Settings);
        LblMainNight.Text = LocalizationService.GetShiftLabel(ShiftType.Night, Lang, false, _state.Settings);
        LblMainFull.Text = LocalizationService.GetShiftLabel(ShiftType.Full, Lang, false, _state.Settings);
        LblMainOvertime.Text = LocalizationService.GetShiftLabel(ShiftType.Overtime, Lang, false, _state.Settings);

        TxtMainDistHeader.Text = LocalizationService.T(Lang, "Günlük Shift Sayıları", "Daily Shift Counts");
        LblMainDailyMorning.Text = LocalizationService.GetShiftLabel(ShiftType.Morning, Lang, false, _state.Settings);
        LblMainDailyMid.Text = LocalizationService.GetShiftLabel(ShiftType.Mid, Lang, false, _state.Settings);
        LblMainDailyEvening.Text = LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, false, _state.Settings);
        LblMainDailyNight.Text = LocalizationService.GetShiftLabel(ShiftType.Night, Lang, false, _state.Settings);
        LblMainDailyFull.Text = LocalizationService.GetShiftLabel(ShiftType.Full, Lang, false, _state.Settings);
        LblMainDailyOvertime.Text = LocalizationService.GetShiftLabel(ShiftType.Overtime, Lang, false, _state.Settings);
        LblMainMandatoryShift.Text = LocalizationService.T(Lang, "Günlük Zorunlu Vardiya (En Az 1):", "Daily Mandatory Shift (Min 1):");
        LblMainOverflowShift.Text = LocalizationService.T(Lang, "Kalan Personel:", "Remaining Staff:");
        TxtMainTwoWorkerPreferEvening.Text = LocalizationService.T(Lang, "2 kişi kaldığında: 1 Sabahçı + 1 Akşamcı", "With 2 workers: 1 Morning + 1 Evening");
        RefreshMainMandatoryShiftCombo();
        RefreshMainOverflowShiftCombo();

        TxtEnableFullMain.Text = LocalizationService.T(Lang, "Full Kalma Ekle", "Add Full Shift");
        BtnClearMainFull.Content = LocalizationService.T(Lang, "Full Seçimlerini Temizle", "Clear Full Selections");
        TxtEnableOvertimeMain.Text = LocalizationService.T(Lang, "Mesai Ekle", "Add Overtime Shift");
        BtnClearMainOvertime.Content = LocalizationService.T(Lang, "Mesai Seçimlerini Temizle", "Clear Overtime Selections");
        BtnBottomInfo.ToolTip = LocalizationService.T(Lang, "Bilgi & Sürüm Kontrolü", "Info & Version Check");

        BtnOpenExportedImage.Content = LocalizationService.T(Lang, "🖼 Görseli Aç", "🖼 Open Image");
        BtnReExportImage.Content = LocalizationService.T(Lang, "💾 Yeniden Dışa Aktar", "💾 Re-Export");
        BtnSignatureForm.Content = LocalizationService.T(Lang, "📄 İmza ve Kabul Formu", "📄 Signature & Acceptance Form");

        TxtHistoryTitle.Text = LocalizationService.T(Lang, "🗂 Geçmiş Shift Kayıtları", "🗂 Shift History");
        BtnClearAllHistory.Content = LocalizationService.T(Lang, "🗑 Tüm Geçmişi Temizle", "🗑 Clear All History");

        TxtRulesFooterTitle.Text = LocalizationService.T(Lang, "📌 Aktif Kurallar", "📌 Active Rules");
        TxtGiftMessage.Text = "c4brky <3";

        UpdateLegendPillColors();
        UpdateLegendTexts();
        RebuildPersonRows();
        RebuildMainFullDaySelectors();
        RebuildMainOvertimeDaySelectors();

        _isLoadingUi = prevLoading;
    }

    private void RefreshLeaveScopeComboItems()
    {
        int prevIdx = CmbQuickLeaveScope.SelectedIndex;
        CmbQuickLeaveScope.Items.Clear();

        DateTime start = _state.TargetStartDate.Date;
        string d0 = WeekDateHelper.GetDayName(start, 0, Lang);
        string d4 = WeekDateHelper.GetDayName(start, 4, Lang);
        string d5 = WeekDateHelper.GetDayName(start, 5, Lang);
        string d6 = WeekDateHelper.GetDayName(start, 6, Lang);

        CmbQuickLeaveScope.Items.Add(LocalizationService.T(Lang, $"İlk 5 Gün ({d0}-{d4})", $"First 5 Days ({d0}-{d4})"));
        CmbQuickLeaveScope.Items.Add(LocalizationService.T(Lang, $"İlk 6 Gün ({d0}-{d5})", $"First 6 Days ({d0}-{d5})"));
        CmbQuickLeaveScope.Items.Add(LocalizationService.T(Lang, $"Tüm Hafta ({d0}-{d6})", $"Full Week ({d0}-{d6})"));

        CmbQuickLeaveScope.SelectedIndex = Math.Clamp(prevIdx >= 0 ? prevIdx : (int)_state.Settings.RandomLeaveScope, 0, 2);
    }

    private void UpdateLegendPillColors()
    {
        ApplyLegendStyle(PillLegendMorning, LegendMorning, ShiftType.Morning);
        ApplyLegendStyle(PillLegendMid, LegendMid, ShiftType.Mid);
        ApplyLegendStyle(PillLegendEvening, LegendEvening, ShiftType.Evening);
        ApplyLegendStyle(PillLegendNight, LegendNight, ShiftType.Night);
        ApplyLegendStyle(PillLegendFull, LegendFull, ShiftType.Full);
        ApplyLegendStyle(PillLegendOvertime, LegendOvertime, ShiftType.Overtime);
        ApplyLegendStyle(PillLegendOff, LegendOff, ShiftType.Off);
        ApplyLegendStyle(PillLegendAnnual, LegendAnnual, ShiftType.AnnualLeave);
        ApplyLegendStyle(PillLegendPaid, LegendPaid, ShiftType.PaidLeave);
        ApplyLegendStyle(PillLegendUnpaid, LegendUnpaid, ShiftType.UnpaidLeave);

        bool isDark = _state.Settings.ThemeMode == AppThemeMode.Dark;
        Color GetHourLabelColor(string key, ShiftType st)
        {
            var preset = ShiftColorPalette.GetPreset(key, st);
            if (isDark) return preset.Fg;
            return Color.FromRgb(
                (byte)Math.Round(preset.Border.R * 0.65),
                (byte)Math.Round(preset.Border.G * 0.65),
                (byte)Math.Round(preset.Border.B * 0.65));
        }

        LblMainMorning.Foreground = new SolidColorBrush(GetHourLabelColor(_state.Settings.MorningColorKey, ShiftType.Morning));
        LblMainMid.Foreground = new SolidColorBrush(GetHourLabelColor(_state.Settings.MidColorKey, ShiftType.Mid));
        LblMainEvening.Foreground = new SolidColorBrush(GetHourLabelColor(_state.Settings.EveningColorKey, ShiftType.Evening));
        LblMainNight.Foreground = new SolidColorBrush(GetHourLabelColor(_state.Settings.NightColorKey, ShiftType.Night));
        LblMainFull.Foreground = new SolidColorBrush(GetHourLabelColor(_state.Settings.FullColorKey, ShiftType.Full));
        LblMainOvertime.Foreground = new SolidColorBrush(GetHourLabelColor(_state.Settings.OvertimeColorKey, ShiftType.Overtime));
    }

    private void ApplyLegendStyle(Border pill, TextBlock tb, ShiftType st)
    {
        bool isDark = _state.Settings.ThemeMode == AppThemeMode.Dark;
        var (_, _, bg, border, fg) = ImageExportService.GetShiftColors(st, null, isDark, _state.Settings);
        pill.Background = new SolidColorBrush(bg);
        pill.BorderBrush = new SolidColorBrush(border);
        tb.Foreground = new SolidColorBrush(fg);
    }

    private void UpdateLegendTexts()
    {
        LegendMorning.Text = LocalizationService.GetShiftLabel(ShiftType.Morning, Lang, true, _state.Settings);
        LegendMid.Text = LocalizationService.GetShiftLabel(ShiftType.Mid, Lang, true, _state.Settings);
        LegendEvening.Text = LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, true, _state.Settings);
        LegendNight.Text = LocalizationService.GetShiftLabel(ShiftType.Night, Lang, true, _state.Settings);
        LegendFull.Text = LocalizationService.GetShiftLabel(ShiftType.Full, Lang, true, _state.Settings);
        LegendOvertime.Text = LocalizationService.GetShiftLabel(ShiftType.Overtime, Lang, true, _state.Settings);
        LegendOff.Text = LocalizationService.GetShiftLabel(ShiftType.Off, Lang, true, _state.Settings);
        LegendAnnual.Text = LocalizationService.GetShiftLabel(ShiftType.AnnualLeave, Lang, true, _state.Settings);
        LegendPaid.Text = LocalizationService.GetShiftLabel(ShiftType.PaidLeave, Lang, true, _state.Settings);
        LegendUnpaid.Text = LocalizationService.GetShiftLabel(ShiftType.UnpaidLeave, Lang, true, _state.Settings);
    }

    private void ScheduleAutoSave()
    {
        if (_isLoadingUi) return;
        _autoSaveTimer.Stop();
        _autoSaveTimer.Start();
    }

    private void PerformAutoSave()
    {
        try
        {
            _persistence.SaveAutoState(_state);
            TxtStatusAutoSave.Text = $"💾 {LocalizationService.T(Lang, "Kaydedildi", "Saved")}: {DateTime.Now:HH:mm:ss}";
        }
        catch
        {
            TxtStatusAutoSave.Text = $"💾 {LocalizationService.T(Lang, "Otomatik Kayıt: Beklemede", "Auto-save: Pending")}";
        }
    }

    private void PopulateMainHourDropdowns()
    {
        var hours = WeekDateHelper.AllHours.Select(h => $"{h:00}").ToList();
        var mins = WeekDateHelper.ValidMinutes.Select(m => $"{m:00}").ToList();

        foreach (var cmb in new[]
                 {
                     MainMorningSH, MainMorningEH, MainMidSH, MainMidEH,
                     MainEveningSH, MainEveningEH, MainNightSH, MainNightEH,
                     MainFullSH, MainFullEH, MainOvertimeSH, MainOvertimeEH
                 })
            cmb.ItemsSource = hours;

        foreach (var cmb in new[]
                 {
                     MainMorningSM, MainMorningEM, MainMidSM, MainMidEM,
                     MainEveningSM, MainEveningEM, MainNightSM, MainNightEM,
                     MainFullSM, MainFullEM, MainOvertimeSM, MainOvertimeEM
                 })
            cmb.ItemsSource = mins;
    }

    private void SyncUiFromState()
    {
        _isLoadingUi = true;

        UpdateSaveFolderUi();

        if (_state.TargetStartDate == default)
            _state.TargetStartDate = WeekDateHelper.GetSuggestedWeekStart();
        else
            _state.TargetStartDate = _state.TargetStartDate.Date;

        DpStartDate.SelectedDate = _state.TargetStartDate;
        DpEndDate.SelectedDate = WeekDateHelper.GetWeekEnd(_state.TargetStartDate);

        ChkBulkLastDay.IsChecked = _state.Settings.BulkLastDayLeave;
        ChkNoLeaveAll.IsChecked = _state.Settings.NoLeaveForAll;
        RefreshLeaveScopeComboItems();

        ChkEnableFullMain.IsChecked = _state.Settings.EnableFullShifts;
        MainFullDaysContainer.Visibility = _state.Settings.EnableFullShifts ? Visibility.Visible : Visibility.Collapsed;

        ChkEnableOvertimeMain.IsChecked = _state.Settings.EnableOvertimeShifts;
        MainOvertimeDaysContainer.Visibility = _state.Settings.EnableOvertimeShifts ? Visibility.Visible : Visibility.Collapsed;

        SyncHourCombosFromSettings();
        SyncMainDistributionFromSettings();
        RebuildPersonRows();
        RebuildMainFullDaySelectors();
        RebuildMainOvertimeDaySelectors();
        UpdateHistoryTabTitle();

        _isLoadingUi = false;
    }

    private void SyncHourCombosFromSettings()
    {
        SetTimeCombo(_state.Settings.MorningTime, MainMorningSH, MainMorningSM, MainMorningEH, MainMorningEM);
        SetTimeCombo(_state.Settings.MidTime, MainMidSH, MainMidSM, MainMidEH, MainMidEM);
        SetTimeCombo(_state.Settings.EveningTime, MainEveningSH, MainEveningSM, MainEveningEH, MainEveningEM);
        SetTimeCombo(_state.Settings.NightTime, MainNightSH, MainNightSM, MainNightEH, MainNightEM);
        SetTimeCombo(_state.Settings.FullTime, MainFullSH, MainFullSM, MainFullEH, MainFullEM);
        SetTimeCombo(_state.Settings.OvertimeTime, MainOvertimeSH, MainOvertimeSM, MainOvertimeEH, MainOvertimeEM);
        UpdateLegendTexts();
    }

    private static void SetTimeCombo(ShiftTimeRange tr, ComboBox sh, ComboBox sm, ComboBox eh, ComboBox em)
    {
        sh.SelectedItem = $"{Math.Clamp(tr.StartHour, 0, 23):00}";
        sm.SelectedItem = $"{(WeekDateHelper.ValidMinutes.Contains(tr.StartMinute) ? tr.StartMinute : 0):00}";
        eh.SelectedItem = $"{Math.Clamp(tr.EndHour, 0, 23):00}";
        em.SelectedItem = $"{(WeekDateHelper.ValidMinutes.Contains(tr.EndMinute) ? tr.EndMinute : 0):00}";
    }

    private static void ReadTimeCombo(ShiftTimeRange tr, ComboBox sh, ComboBox sm, ComboBox eh, ComboBox em)
    {
        if (sh.SelectedItem is string s1 && int.TryParse(s1, out int v1)) tr.StartHour = v1;
        if (sm.SelectedItem is string s2 && int.TryParse(s2, out int v2)) tr.StartMinute = v2;
        if (eh.SelectedItem is string s3 && int.TryParse(s3, out int v3)) tr.EndHour = v3;
        if (em.SelectedItem is string s4 && int.TryParse(s4, out int v4)) tr.EndMinute = v4;
    }

    private void RebuildPersonRows()
    {
        PersonRowsPanel.Children.Clear();
        bool disableIndividualLeaves = _state.Settings.BulkLastDayLeave || _state.Settings.NoLeaveForAll;
        DateTime weekStart = _state.TargetStartDate.Date;

        for (int i = 0; i < _state.People.Count; i++)
        {
            int idx = i;
            var person = _state.People[idx];

            var rowBorder = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(7, 6, 7, 6),
                Margin = new Thickness(0, 0, 0, 6)
            };
            rowBorder.SetResourceReference(Border.BackgroundProperty, "SubtleFillBrush");
            rowBorder.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 80 });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });

            var numBadge = new Border
            {
                CornerRadius = new CornerRadius(6),
                Width = 20,
                Height = 20,
                VerticalAlignment = VerticalAlignment.Center
            };
            numBadge.SetResourceReference(Border.BackgroundProperty, "AccentLightBrush");
            var numText = new TextBlock
            {
                Text = $"{idx + 1}",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            numText.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            numBadge.Child = numText;
            Grid.SetColumn(numBadge, 0);
            grid.Children.Add(numBadge);

            var txtName = new TextBox
            {
                Text = person.Name,
                Height = 29,
                ToolTip = LocalizationService.T(Lang, "Personel adını girin", "Enter staff name")
            };
            txtName.TextChanged += (_, _) =>
            {
                if (_isLoadingUi) return;
                person.Name = txtName.Text;
                RebuildMainFullDaySelectors();
                OnInputsChanged(invalidateSchedule: true);
            };
            Grid.SetColumn(txtName, 1);
            grid.Children.Add(txtName);

            var cmbMode = new ComboBox
            {
                Height = 29,
                IsEnabled = !disableIndividualLeaves,
                ToolTip = LocalizationService.T(Lang, "İzin tercihi", "Leave mode")
            };
            cmbMode.Items.Add(LocalizationService.T(Lang, "Rastgele", "Random"));
            cmbMode.Items.Add(LocalizationService.T(Lang, "Belirli Gün", "Fixed Day"));
            cmbMode.Items.Add(LocalizationService.T(Lang, "İzin Yok", "No Leave"));
            cmbMode.Items.Add(LocalizationService.T(Lang, "Senelik İzin", "Annual Leave"));
            cmbMode.Items.Add(LocalizationService.T(Lang, "Ücretli İzin", "Paid Leave"));
            cmbMode.Items.Add(LocalizationService.T(Lang, "Ücretsiz İzin", "Unpaid Leave"));
            cmbMode.SelectedIndex = Math.Clamp((int)person.LeaveMode, 0, 5);

            var cmbDay = new ComboBox
            {
                Height = 29,
                IsEnabled = !disableIndividualLeaves && person.LeaveMode == LeaveMode.FixedDay,
                Visibility = person.IsSpecialLeaveMode ? Visibility.Collapsed : Visibility.Visible,
                ToolTip = LocalizationService.T(Lang, "Sabit izin günü", "Fixed leave day")
            };
            for (int d = 0; d < 7; d++)
                cmbDay.Items.Add(WeekDateHelper.GetDayName(weekStart, d, Lang));
            cmbDay.SelectedIndex = Math.Clamp(person.SelectedDayIndex, 0, 6);

            var btnDateRange = new Button
            {
                Height = 29,
                Padding = new Thickness(5, 2, 5, 2),
                FontSize = 10.5,
                Style = (Style)FindResource("SecondaryButton"),
                IsEnabled = !disableIndividualLeaves,
                Visibility = person.IsSpecialLeaveMode ? Visibility.Visible : Visibility.Collapsed,
                Content = FormatLeaveRangeButtonText(person),
                ToolTip = FormatLeaveRangeTooltip(person)
            };

            cmbMode.SelectionChanged += (_, _) =>
            {
                if (_isLoadingUi) return;
                person.LeaveMode = (LeaveMode)Math.Clamp(cmbMode.SelectedIndex, 0, 5);
                bool isSpecial = person.IsSpecialLeaveMode;
                cmbDay.Visibility = isSpecial ? Visibility.Collapsed : Visibility.Visible;
                cmbDay.IsEnabled = !disableIndividualLeaves && person.LeaveMode == LeaveMode.FixedDay;
                btnDateRange.Visibility = isSpecial ? Visibility.Visible : Visibility.Collapsed;
                btnDateRange.Content = FormatLeaveRangeButtonText(person);
                btnDateRange.ToolTip = FormatLeaveRangeTooltip(person);
                OnInputsChanged(invalidateSchedule: true);
            };

            cmbDay.SelectionChanged += (_, _) =>
            {
                if (_isLoadingUi) return;
                if (cmbDay.SelectedIndex >= 0)
                {
                    person.SelectedDayIndex = cmbDay.SelectedIndex;
                    OnInputsChanged(invalidateSchedule: true);
                }
            };

            btnDateRange.Click += (_, _) =>
            {
                var dlg = new LeaveRangeWindow(
                    Lang,
                    person.Name,
                    person.LeaveMode,
                    weekStart,
                    person.LeaveRangeStart,
                    person.LeaveRangeEnd)
                { Owner = this };

                if (dlg.ShowDialog() == true)
                {
                    person.LeaveRangeStart = dlg.SelectedStart;
                    person.LeaveRangeEnd = dlg.SelectedEnd;
                    btnDateRange.Content = FormatLeaveRangeButtonText(person);
                    btnDateRange.ToolTip = FormatLeaveRangeTooltip(person);
                    OnInputsChanged(invalidateSchedule: true);
                }
            };

            Grid.SetColumn(cmbMode, 3);
            grid.Children.Add(cmbMode);

            var daySlot = new Grid();
            daySlot.Children.Add(cmbDay);
            daySlot.Children.Add(btnDateRange);
            Grid.SetColumn(daySlot, 5);
            grid.Children.Add(daySlot);

            var btnRemove = new Button
            {
                Content = "✕",
                Width = 24,
                Height = 24,
                Padding = new Thickness(0),
                Margin = new Thickness(4, 0, 0, 0),
                Style = (Style)FindResource("SecondaryButton"),
                IsEnabled = _state.People.Count > 3,
                ToolTip = _state.People.Count > 3
                    ? LocalizationService.T(Lang, "Kişiyi listeden çıkar", "Remove staff")
                    : LocalizationService.T(Lang, "En az 3 kişi gereklidir", "Minimum 3 staff required")
            };
            btnRemove.Click += (_, _) =>
            {
                if (_state.People.Count <= 3) return;
                string removedId = _state.People[idx].Id;
                _state.People.RemoveAt(idx);
                for (int d = 0; d < _state.Settings.FullPersonIdByDay.Count; d++)
                {
                    if (_state.Settings.FullPersonIdByDay[d] == removedId)
                        _state.Settings.FullPersonIdByDay[d] = null;
                }
                foreach (var dayList in _state.Settings.FullPersonIdsByDay)
                    dayList.Remove(removedId);
                foreach (var dayList in _state.Settings.OvertimePersonIdsByDay)
                    dayList.Remove(removedId);
                RebuildPersonRows();
                RebuildMainFullDaySelectors();
                RebuildMainOvertimeDaySelectors();
                OnInputsChanged(invalidateSchedule: true);
            };
            Grid.SetColumn(btnRemove, 6);
            grid.Children.Add(btnRemove);

            rowBorder.Child = grid;
            PersonRowsPanel.Children.Add(rowBorder);
        }

        BtnAddPerson.IsEnabled = _state.People.Count < 50;
        RefreshMainDailyCountRanges();
        CheckManualLeaveOverlapWarning();
    }

    private string FormatLeaveRangeButtonText(PersonConfig person)
    {
        if (person.LeaveRangeStart.HasValue && person.LeaveRangeEnd.HasValue && person.SpecialLeaveDayCount > 0)
        {
            string unit = Lang == AppLanguage.En ? "d" : "g";
            return $"📅 {WeekDateHelper.FormatShortDate(person.LeaveRangeStart.Value, Lang)} ({person.SpecialLeaveDayCount}{unit})";
        }
        return LocalizationService.T(Lang, "📅 Tarih Seç", "📅 Pick Dates");
    }

    private string FormatLeaveRangeTooltip(PersonConfig person)
    {
        if (person.LeaveRangeStart.HasValue && person.LeaveRangeEnd.HasValue && person.SpecialLeaveDayCount > 0)
        {
            string startStr = WeekDateHelper.FormatFullDate(person.LeaveRangeStart.Value, Lang);
            string endStr = WeekDateHelper.FormatFullDate(person.LeaveRangeEnd.Value, Lang);
            return LocalizationService.T(
                Lang,
                $"{startStr} - {endStr} ({person.SpecialLeaveDayCount} gün) — Değiştirmek için tıklayın",
                $"{startStr} - {endStr} ({person.SpecialLeaveDayCount} days) — Click to edit");
        }
        return LocalizationService.T(Lang, "İzin tarih aralığını seçmek için tıklayın", "Click to select leave date range");
    }

    private void RebuildMainFullDaySelectors()
    {
        _state.Settings.FullPersonIdsByDay = CustomizationSettings.NormalizeMultiDayLists(_state.Settings.FullPersonIdsByDay);
        RebuildMainMultiDaySelectors(
            MainFullDaysPanel,
            _state.Settings.FullPersonIdsByDay,
            LocalizationService.T(Lang, "— Full Yok —", "— None —"));
    }

    private void RebuildMainOvertimeDaySelectors()
    {
        _state.Settings.OvertimePersonIdsByDay = CustomizationSettings.NormalizeMultiDayLists(_state.Settings.OvertimePersonIdsByDay);
        RebuildMainMultiDaySelectors(
            MainOvertimeDaysPanel,
            _state.Settings.OvertimePersonIdsByDay,
            LocalizationService.T(Lang, "— Mesai Yok —", "— None —"));
    }

    private void RebuildMainMultiDaySelectors(StackPanel targetPanel, List<List<string>> selectedByDay, string emptyLabel)
    {
        targetPanel.Children.Clear();
        DateTime weekStart = _state.TargetStartDate.Date;

        for (int d = 0; d < 7; d++)
        {
            int dayIndex = d;
            var rowGrid = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var tb = new TextBlock
            {
                Text = WeekDateHelper.GetDayName(weekStart, dayIndex, Lang),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            Grid.SetColumn(tb, 0);
            rowGrid.Children.Add(tb);

            var btn = new Button
            {
                Height = 28,
                Padding = new Thickness(8, 3, 8, 3),
                FontSize = 11.5,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Style = (Style)FindResource("SecondaryButton"),
                Content = FormatMainSelectedPeopleSummary(selectedByDay[dayIndex], emptyLabel)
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
                    MinWidth = Math.Max(185, btn.ActualWidth)
                };
                card.SetResourceReference(Border.BackgroundProperty, "CardBgBrush");
                card.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");

                var listStack = new StackPanel();
                foreach (var p in _state.People)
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
                        btn.Content = FormatMainSelectedPeopleSummary(selectedByDay[dayIndex], emptyLabel);
                        OnInputsChanged(invalidateSchedule: true);
                    };
                    chk.Unchecked += (_, _) =>
                    {
                        selectedByDay[dayIndex].Remove(capturedId);
                        btn.Content = FormatMainSelectedPeopleSummary(selectedByDay[dayIndex], emptyLabel);
                        OnInputsChanged(invalidateSchedule: true);
                    };
                    listStack.Children.Add(chk);
                }

                card.Child = new ScrollViewer { MaxHeight = 200, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = listStack };
                popup.Child = card;
                popup.IsOpen = true;
            };

            Grid.SetColumn(btn, 1);
            rowGrid.Children.Add(btn);
            targetPanel.Children.Add(rowGrid);
        }
    }

    private string FormatMainSelectedPeopleSummary(List<string> ids, string emptyLabel)
    {
        if (ids == null || ids.Count == 0) return emptyLabel;
        var names = ids
            .Select(id => _state.People.FirstOrDefault(p => p.Id == id)?.Name)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n!.Trim())
            .ToList();
        if (names.Count == 0) return emptyLabel;
        if (names.Count <= 2) return string.Join(", ", names);
        return LocalizationService.T(Lang, $"{names.Count} kişi seçili", $"{names.Count} selected");
    }

    private void CheckManualLeaveOverlapWarning()
    {
        if (_state.Settings.BulkLastDayLeave || _state.Settings.NoLeaveForAll || _state.Settings.AllowLeaveOverlap)
        {
            BannerOverlapWarning.Visibility = Visibility.Collapsed;
            return;
        }

        DateTime weekStart = _state.TargetStartDate.Date;
        var conflicts = _state.People
            .Where(p => p.LeaveMode == LeaveMode.FixedDay)
            .GroupBy(p => p.SelectedDayIndex)
            .Where(g => g.Count() > 1)
            .Select(g => WeekDateHelper.GetDayName(weekStart, g.Key, Lang))
            .ToList();

        if (conflicts.Count > 0)
        {
            TxtOverlapWarning.Text = LocalizationService.T(
                Lang,
                $"⚠ İzin çakışması: {string.Join(", ", conflicts)} günü birden fazla kişiye seçildi.",
                $"⚠ Leave overlap: {string.Join(", ", conflicts)} selected for multiple staff.");
            BannerOverlapWarning.Visibility = Visibility.Visible;
        }
        else
        {
            BannerOverlapWarning.Visibility = Visibility.Collapsed;
        }
    }

    private void OnInputsChanged(bool invalidateSchedule)
    {
        if (invalidateSchedule && _state.CurrentSchedule != null)
            _state.CurrentSchedule = null;

        CheckManualLeaveOverlapWarning();
        RefreshDynamicStatusAndRules();
        RenderShiftTable();
        ScheduleAutoSave();
    }

    private void RefreshDynamicStatusAndRules()
    {
        if (_state.Settings.NoLeaveForAll)
            TxtStatusLeave.Text = LocalizationService.T(Lang, "🚫 İzin: Kapalı", "🚫 Leave: Off");
        else if (_state.Settings.BulkLastDayLeave)
        {
            string d6 = WeekDateHelper.GetDayName(_state.TargetStartDate, 6, Lang);
            TxtStatusLeave.Text = LocalizationService.T(Lang, $"📅 İzin: Toplu {d6}", $"📅 Leave: Bulk {d6}");
        }
        else
        {
            int manual = _state.People.Count(p => p.LeaveMode == LeaveMode.FixedDay);
            int rnd = _state.People.Count(p => p.LeaveMode == LeaveMode.Random);
            int noLeave = _state.People.Count(p => p.LeaveMode == LeaveMode.NoLeave);
            int special = _state.People.Count(p => p.IsSpecialLeaveMode);

            var parts = new List<string>();
            if (rnd > 0) parts.Add(LocalizationService.T(Lang, $"{rnd} Rastgele", $"{rnd} Random"));
            if (manual > 0) parts.Add(LocalizationService.T(Lang, $"{manual} Sabit", $"{manual} Fixed"));
            if (special > 0) parts.Add(LocalizationService.T(Lang, $"{special} Özel", $"{special} Special"));
            if (noLeave > 0) parts.Add(LocalizationService.T(Lang, $"{noLeave} Mesai", $"{noLeave} Overtime"));

            if (parts.Count == 1 && rnd == _state.People.Count)
                TxtStatusLeave.Text = LocalizationService.T(Lang, "🌴 İzin: Tümü Rastgele", "🌴 Leave: All Random");
            else if (parts.Count > 1)
                TxtStatusLeave.Text = LocalizationService.T(Lang, $"🌴 İzin: Karışık ({string.Join(", ", parts)})", $"🌴 Leave: Mixed ({string.Join(", ", parts)})");
            else if (parts.Count == 1)
                TxtStatusLeave.Text = LocalizationService.T(Lang, $"🌴 İzin: {parts[0]}", $"🌴 Leave: {parts[0]}");
            else
                TxtStatusLeave.Text = LocalizationService.T(Lang, "🌴 İzin: Rastgele", "🌴 Leave: Random");
        }

        var priorCount = GetApplicablePriorWeeksCount(_state.TargetStartDate);

        bool showFullLegend = _state.Settings.EnableFullShifts ||
                              (_state.Settings.EnableDistributionCustomization && _state.Settings.DailyFullCount > 0) ||
                              (_state.CurrentSchedule?.HasFullShifts ?? false) ||
                              (_state.CurrentSchedule?.Rows.Any(r => r.Days.Any(d => d == ShiftType.Full)) ?? false);
        PillLegendFull.Visibility = showFullLegend ? Visibility.Visible : Visibility.Collapsed;

        bool showNightLegend = (_state.Settings.EnableDistributionCustomization && (_state.Settings.DailyNightCount > 0 || _state.Settings.MandatoryShiftType == ShiftType.Night)) ||
                               (_state.CurrentSchedule?.Rows.Any(r => r.Days.Any(d => d == ShiftType.Night)) ?? false);
        PillLegendNight.Visibility = showNightLegend ? Visibility.Visible : Visibility.Collapsed;

        bool showOvertimeLegend = _state.Settings.NoLeaveForAll ||
                                  _state.People.Any(p => p.LeaveMode == LeaveMode.NoLeave) ||
                                  (_state.CurrentSchedule?.Rows.Any(r => r.Days.Any(d => d == ShiftType.Overtime)) ?? false);
        PillLegendOvertime.Visibility = showOvertimeLegend ? Visibility.Visible : Visibility.Collapsed;

        bool hasAnnual = _state.People.Any(p => p.LeaveMode == LeaveMode.AnnualLeave) ||
                         (_state.CurrentSchedule?.Rows.Any(r => r.Days.Any(d => d == ShiftType.AnnualLeave)) ?? false);
        bool hasPaid = _state.People.Any(p => p.LeaveMode == LeaveMode.PaidLeave) ||
                       (_state.CurrentSchedule?.Rows.Any(r => r.Days.Any(d => d == ShiftType.PaidLeave)) ?? false);
        bool hasUnpaid = _state.People.Any(p => p.LeaveMode == LeaveMode.UnpaidLeave) ||
                         (_state.CurrentSchedule?.Rows.Any(r => r.Days.Any(d => d == ShiftType.UnpaidLeave)) ?? false);

        PillLegendAnnual.Visibility = hasAnnual ? Visibility.Visible : Visibility.Collapsed;
        PillLegendPaid.Visibility = hasPaid ? Visibility.Visible : Visibility.Collapsed;
        PillLegendUnpaid.Visibility = hasUnpaid ? Visibility.Visible : Visibility.Collapsed;

        var rules = ShiftGeneratorService.BuildActiveRulesList(_state.People, _state.Settings, priorCount, _state.TargetStartDate);
        RulesListControl.ItemsSource = rules;
    }

    private int GetApplicablePriorWeeksCount(DateTime targetStartDate)
    {
        var prior = _history.Where(s => s.WeekStartDate.Date < targetStartDate.Date).Take(2).Count();
        if (prior == 0 && _history.Count > 0)
            prior = Math.Min(2, _history.Count);
        return prior;
    }

    private void RenderShiftTable()
    {
        ShiftTableGrid.Children.Clear();
        ShiftTableGrid.ColumnDefinitions.Clear();
        ShiftTableGrid.RowDefinitions.Clear();

        var schedule = _state.CurrentSchedule;
        bool isGenerated = schedule != null;
        DateTime weekStart = isGenerated ? schedule!.WeekStartDate : _state.TargetStartDate;
        string weekLabel = WeekDateHelper.GetWeekDisplayLabel(weekStart, Lang);

        TxtTableTitle.Text = weekLabel;

        if (isGenerated)
        {
            TxtScheduleState.Text = LocalizationService.T(Lang, "✓ Hazır", "✓ Ready");
            TxtScheduleState.SetResourceReference(TextBlock.ForegroundProperty, "SuccessTextBrush");
            BadgeScheduleState.SetResourceReference(Border.BackgroundProperty, "SuccessBgBrush");

            BtnOpenExportedImage.Visibility = !string.IsNullOrEmpty(schedule!.ImageFilePath) && File.Exists(schedule.ImageFilePath)
                ? Visibility.Visible
                : Visibility.Collapsed;
            BtnReExportImage.Visibility = Visibility.Visible;
            BtnSignatureForm.Visibility = Visibility.Visible;
            BadgeManualEditHint.Visibility = Visibility.Visible;

            if (schedule.Warnings.Count > 0)
            {
                TxtScheduleNotes.Text = string.Join("\n", schedule.Warnings);
                BannerScheduleNotes.Visibility = Visibility.Visible;
            }
            else
            {
                BannerScheduleNotes.Visibility = Visibility.Collapsed;
            }
        }
        else
        {
            TxtScheduleState.Text = LocalizationService.T(Lang, "Taslak", "Draft");
            TxtScheduleState.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            BadgeScheduleState.SetResourceReference(Border.BackgroundProperty, "SubtleFillBrush");
            BtnOpenExportedImage.Visibility = Visibility.Collapsed;
            BtnReExportImage.Visibility = Visibility.Collapsed;
            BtnSignatureForm.Visibility = Visibility.Collapsed;
            BadgeManualEditHint.Visibility = Visibility.Collapsed;
            BannerScheduleNotes.Visibility = Visibility.Collapsed;
        }

        bool showSummary = isGenerated ? schedule!.ShowSummaryColumns : _state.Settings.ShowSummaryColumns;
        bool showFullCol = isGenerated
            ? (schedule!.HasFullShifts || schedule.Rows.Any(r => r.FullCount > 0))
            : (_state.Settings.EnableFullShifts && _state.Settings.FullPersonIdsByDay.Any(list => list.Count > 0));

        ShiftTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(142) });
        for (int d = 0; d < 7; d++)
            ShiftTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 94 });

        if (showSummary)
        {
            ShiftTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });
            ShiftTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
            if (showFullCol)
                ShiftTableGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });
        }

        int rowCount = isGenerated ? schedule!.Rows.Count : _state.People.Count;
        ShiftTableGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int r = 0; r < rowCount; r++)
            ShiftTableGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        bool isDark = _state.Settings.ThemeMode == AppThemeMode.Dark;
        Color headerBg = isDark ? Color.FromRgb(36, 39, 44) : Color.FromRgb(216, 223, 234);
        Color rowEven = isDark ? Color.FromRgb(28, 30, 34) : Color.FromRgb(247, 249, 252);
        Color rowOdd = isDark ? Color.FromRgb(33, 36, 41) : Color.FromRgb(233, 238, 246);
        Color lineColor = Colors.Black;

        AddHeaderCell(0, LocalizationService.T(Lang, "PERSONEL", "STAFF"), false, headerBg, lineColor);
        for (int d = 0; d < 7; d++)
            AddHeaderCell(d + 1, WeekDateHelper.GetDayHeaderLabel(weekStart, d, Lang), true, headerBg, lineColor);

        if (showSummary)
        {
            AddHeaderCell(8, LocalizationService.T(Lang, "Sabah+Ara", "Morning+Mid"), true, headerBg, lineColor);
            AddHeaderCell(9, LocalizationService.GetShiftLabel(ShiftType.Evening, Lang, false), true, headerBg, lineColor);
            if (showFullCol)
                AddHeaderCell(10, "Full", true, headerBg, lineColor);
        }

        if (isGenerated)
        {
            for (int r = 0; r < schedule!.Rows.Count; r++)
            {
                var personRow = schedule.Rows[r];
                var rowBg = r % 2 == 0 ? rowEven : rowOdd;

                AddPersonNameCell(r + 1, personRow.PersonName, rowBg, lineColor);

                for (int d = 0; d < 7; d++)
                    AddShiftPillCell(r, d, personRow.Days[d], schedule, rowBg, lineColor);

                if (showSummary)
                {
                    string mAbbr = Lang == AppLanguage.En ? "M" : "S";
                    string midAbbr = Lang == AppLanguage.En ? "Mid" : "A";
                    AddSummaryCell(r + 1, 8, $"{personRow.EarlyTotal} ({personRow.MorningCount}{mAbbr}+{personRow.MidCount}{midAbbr})", rowBg, lineColor, true);
                    AddSummaryCell(r + 1, 9, $"{personRow.EveningCount}", rowBg, lineColor, false);
                    if (showFullCol)
                        AddSummaryCell(r + 1, 10, $"{personRow.FullCount}", rowBg, lineColor, personRow.FullCount > 0);
                }
            }
        }
        else
        {
            for (int r = 0; r < _state.People.Count; r++)
            {
                var p = _state.People[r];
                var rowBg = r % 2 == 0 ? rowEven : rowOdd;
                string displayName = string.IsNullOrWhiteSpace(p.Name)
                    ? LocalizationService.T(Lang, $"Kişi {r + 1}", $"Staff {r + 1}")
                    : p.Name.Trim();

                AddPersonNameCell(r + 1, displayName, rowBg, lineColor);

                for (int d = 0; d < 7; d++)
                    AddDraftCell(r + 1, d + 1, p, d, rowBg, lineColor);

                if (showSummary)
                {
                    AddSummaryCell(r + 1, 8, "—", rowBg, lineColor, false);
                    AddSummaryCell(r + 1, 9, "—", rowBg, lineColor, false);
                    if (showFullCol)
                        AddSummaryCell(r + 1, 10, "—", rowBg, lineColor, false);
                }
            }
        }
    }

    private static Thickness GetInnerGridBorderThickness(Grid grid, int row, int col)
    {
        bool isLastCol = col >= grid.ColumnDefinitions.Count - 1;
        bool isLastRow = row >= grid.RowDefinitions.Count - 1;
        return new Thickness(0, 0, isLastCol ? 0 : 1, isLastRow ? 0 : 1);
    }

    private void AddHeaderCell(int col, string text, bool centered, Color bg, Color lineColor)
    {
        var border = new Border
        {
            Background = new SolidColorBrush(bg),
            BorderBrush = new SolidColorBrush(lineColor),
            BorderThickness = GetInnerGridBorderThickness(ShiftTableGrid, 0, col),
            Padding = new Thickness(8, 10, 8, 10)
        };
        var tb = new TextBlock
        {
            Text = text,
            FontSize = 11.5,
            FontWeight = FontWeights.Bold,
            TextAlignment = centered ? TextAlignment.Center : TextAlignment.Left,
            HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        border.Child = tb;
        Grid.SetRow(border, 0);
        Grid.SetColumn(border, col);
        ShiftTableGrid.Children.Add(border);
    }

    private void AddPersonNameCell(int row, string name, Color bg, Color lineColor)
    {
        var border = new Border
        {
            Background = new SolidColorBrush(bg),
            BorderBrush = new SolidColorBrush(lineColor),
            BorderThickness = GetInnerGridBorderThickness(ShiftTableGrid, row, 0),
            Padding = new Thickness(10, 10, 10, 10)
        };
        var tb = new TextBlock
        {
            Text = name,
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        border.Child = tb;
        Grid.SetRow(border, row);
        Grid.SetColumn(border, 0);
        ShiftTableGrid.Children.Add(border);
    }

    private void AddShiftPillCell(int rowIdx, int dayIdx, ShiftType st, WeeklySchedule schedule, Color rowBg, Color lineColor)
    {
        schedule.Language = Lang;
        schedule.MorningTime = _state.Settings.MorningTime.Clone();
        schedule.MidTime = _state.Settings.MidTime.Clone();
        schedule.EveningTime = _state.Settings.EveningTime.Clone();
        schedule.NightTime = _state.Settings.NightTime.Clone();
        schedule.FullTime = _state.Settings.FullTime.Clone();
        schedule.OvertimeTime = _state.Settings.OvertimeTime.Clone();
        schedule.MorningColorKey = _state.Settings.MorningColorKey;
        schedule.MidColorKey = _state.Settings.MidColorKey;
        schedule.EveningColorKey = _state.Settings.EveningColorKey;
        schedule.NightColorKey = _state.Settings.NightColorKey;
        schedule.FullColorKey = _state.Settings.FullColorKey;
        schedule.OvertimeColorKey = _state.Settings.OvertimeColorKey;
        schedule.OffColorKey = _state.Settings.OffColorKey;
        schedule.AnnualLeaveColorKey = _state.Settings.AnnualLeaveColorKey;
        schedule.PaidLeaveColorKey = _state.Settings.PaidLeaveColorKey;
        schedule.UnpaidLeaveColorKey = _state.Settings.UnpaidLeaveColorKey;
        schedule.CustomMorningLabel = _state.Settings.CustomMorningLabel;
        schedule.CustomMidLabel = _state.Settings.CustomMidLabel;
        schedule.CustomEveningLabel = _state.Settings.CustomEveningLabel;
        schedule.CustomNightLabel = _state.Settings.CustomNightLabel;
        schedule.CustomFullLabel = _state.Settings.CustomFullLabel;
        schedule.CustomOvertimeLabel = _state.Settings.CustomOvertimeLabel;
        schedule.CustomOffLabel = _state.Settings.CustomOffLabel;
        schedule.CustomAnnualLeaveLabel = _state.Settings.CustomAnnualLeaveLabel;
        schedule.CustomPaidLeaveLabel = _state.Settings.CustomPaidLeaveLabel;
        schedule.CustomUnpaidLeaveLabel = _state.Settings.CustomUnpaidLeaveLabel;

        bool isDark = _state.Settings.ThemeMode == AppThemeMode.Dark;
        var (label, timeText, pillBg, pillBorder, pillFg) = ImageExportService.GetShiftColors(st, schedule, isDark);
        if (st.IsAnyLeave() && !schedule.ShowHoursInTable)
        {
            label = LocalizationService.GetShiftLabel(st, Lang, true);
            timeText = string.Empty;
        }

        var cell = new Border
        {
            Background = new SolidColorBrush(rowBg),
            BorderBrush = new SolidColorBrush(lineColor),
            BorderThickness = GetInnerGridBorderThickness(ShiftTableGrid, rowIdx + 1, dayIdx + 1),
            Padding = new Thickness(0)
        };

        var scaleTransform = new ScaleTransform(1.0, 1.0);
        var pill = new Border
        {
            Background = new SolidColorBrush(pillBg),
            BorderBrush = new SolidColorBrush(pillBorder),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(0),
            Padding = new Thickness(6, 7, 6, 7),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Cursor = Cursors.Hand,
            RenderTransform = scaleTransform,
            RenderTransformOrigin = new Point(0.5, 0.5),
            ToolTip = LocalizationService.T(Lang, "Elle düzenlemek için tıklayın", "Click to edit manually")
        };

        pill.MouseEnter += (_, _) =>
        {
            Panel.SetZIndex(cell, 10);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.07, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease });
            scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.07, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease });
        };

        pill.MouseLeave += (_, _) =>
        {
            Panel.SetZIndex(cell, 0);
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease });
            scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(120)) { EasingFunction = ease });
        };

        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11.5,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(pillFg),
            HorizontalAlignment = HorizontalAlignment.Center
        });

        if (schedule.ShowHoursInTable && !string.IsNullOrEmpty(timeText))
        {
            sp.Children.Add(new TextBlock
            {
                Text = timeText,
                FontSize = 10,
                Foreground = new SolidColorBrush(pillFg),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0),
                Opacity = 0.92
            });
        }

        pill.Child = sp;

        pill.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            OpenShiftEditMenu(pill, schedule, rowIdx, dayIdx);
        };

        cell.Child = pill;
        Grid.SetRow(cell, rowIdx + 1);
        Grid.SetColumn(cell, dayIdx + 1);
        ShiftTableGrid.Children.Add(cell);
    }

    private void OpenShiftEditMenu(FrameworkElement target, WeeklySchedule schedule, int rowIdx, int dayIdx)
    {
        var menu = new ContextMenu();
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

        foreach (var candidate in shiftTypes)
        {
            var (_, _, _, _, fg) = ImageExportService.GetShiftColors(candidate, schedule, true);
            string shiftName = LocalizationService.GetShiftLabel(candidate, Lang, false, _state.Settings, schedule);

            var headerPanel = new StackPanel { Orientation = Orientation.Horizontal };
            headerPanel.Children.Add(new TextBlock
            {
                Text = "●",
                Foreground = new SolidColorBrush(fg),
                FontSize = 12,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            headerPanel.Children.Add(new TextBlock
            {
                Text = shiftName,
                VerticalAlignment = VerticalAlignment.Center
            });

            var item = new MenuItem { Header = headerPanel };
            var chosenType = candidate;
            item.Click += (_, _) =>
            {
                UpdateScheduleCell(schedule, rowIdx, dayIdx, chosenType);
            };
            menu.Items.Add(item);
        }

        menu.PlacementTarget = target;
        menu.IsOpen = true;
    }

    private void UpdateScheduleCell(WeeklySchedule schedule, int rowIdx, int dayIdx, ShiftType newType)
    {
        if (rowIdx < 0 || rowIdx >= schedule.Rows.Count || dayIdx < 0 || dayIdx >= 7) return;

        var row = schedule.Rows[rowIdx];
        row.Days[dayIdx] = newType;

        row.MorningCount = row.Days.Count(d => d == ShiftType.Morning);
        row.MidCount = row.Days.Count(d => d == ShiftType.Mid);
        row.EveningCount = row.Days.Count(d => d == ShiftType.Evening);
        row.NightCount = row.Days.Count(d => d == ShiftType.Night);
        row.OvertimeCount = row.Days.Count(d => d == ShiftType.Overtime);
        row.OffCount = row.Days.Count(d => d.IsAnyLeave());
        row.FullCount = row.Days.Count(d => d == ShiftType.Full);

        schedule.HasFullShifts = schedule.Rows.Any(r => r.FullCount > 0);
        schedule.ShowHoursInTable = _state.Settings.ShowHoursInTable;
        schedule.ShowSummaryColumns = _state.Settings.ShowSummaryColumns;
        schedule.Language = Lang;
        schedule.MorningColorKey = _state.Settings.MorningColorKey;
        schedule.MidColorKey = _state.Settings.MidColorKey;
        schedule.EveningColorKey = _state.Settings.EveningColorKey;
        schedule.NightColorKey = _state.Settings.NightColorKey;
        schedule.FullColorKey = _state.Settings.FullColorKey;
        schedule.OvertimeColorKey = _state.Settings.OvertimeColorKey;
        schedule.OffColorKey = _state.Settings.OffColorKey;
        schedule.AnnualLeaveColorKey = _state.Settings.AnnualLeaveColorKey;
        schedule.PaidLeaveColorKey = _state.Settings.PaidLeaveColorKey;
        schedule.UnpaidLeaveColorKey = _state.Settings.UnpaidLeaveColorKey;
        schedule.CustomMorningLabel = _state.Settings.CustomMorningLabel;
        schedule.CustomMidLabel = _state.Settings.CustomMidLabel;
        schedule.CustomEveningLabel = _state.Settings.CustomEveningLabel;
        schedule.CustomNightLabel = _state.Settings.CustomNightLabel;
        schedule.CustomFullLabel = _state.Settings.CustomFullLabel;
        schedule.CustomOvertimeLabel = _state.Settings.CustomOvertimeLabel;
        schedule.CustomOffLabel = _state.Settings.CustomOffLabel;
        schedule.CustomAnnualLeaveLabel = _state.Settings.CustomAnnualLeaveLabel;
        schedule.CustomPaidLeaveLabel = _state.Settings.CustomPaidLeaveLabel;
        schedule.CustomUnpaidLeaveLabel = _state.Settings.CustomUnpaidLeaveLabel;

        try
        {
            string imgPath = _exporter.ExportScheduleImage(schedule, _state.SaveFolderPath, _state.Settings.ExportFormat, _state.Settings.ThemeMode);
            schedule.ImageFilePath = imgPath;
        }
        catch
        {
            // Keep manual edit flow uninterrupted if image folder is temporarily inaccessible
        }

        _persistence.SaveToHistory(schedule);
        _history = _persistence.LoadHistory();

        RefreshDynamicStatusAndRules();
        RenderShiftTable();
        RenderHistoryList();
        PerformAutoSave();
    }

    private void AddDraftCell(int row, int col, PersonConfig person, int dayIdx, Color rowBg, Color lineColor)
    {
        DateTime cellDate = _state.TargetStartDate.Date.AddDays(dayIdx);
        bool isSpecialLeave = person.IsDateInSpecialLeave(cellDate);
        bool isKnownLeave =
            !isSpecialLeave &&
            ((!_state.Settings.NoLeaveForAll && _state.Settings.BulkLastDayLeave && dayIdx == 6) ||
             (!_state.Settings.NoLeaveForAll && !_state.Settings.BulkLastDayLeave && person.LeaveMode == LeaveMode.FixedDay && person.SelectedDayIndex == dayIdx));

        bool isKnownFull = _state.Settings.EnableFullShifts &&
                           dayIdx < _state.Settings.FullPersonIdsByDay.Count &&
                           _state.Settings.FullPersonIdsByDay[dayIdx].Contains(person.Id);

        bool isKnownOvertime = _state.Settings.EnableOvertimeShifts &&
                               dayIdx < _state.Settings.OvertimePersonIdsByDay.Count &&
                               _state.Settings.OvertimePersonIdsByDay[dayIdx].Contains(person.Id);

        var cell = new Border
        {
            Background = new SolidColorBrush(rowBg),
            BorderBrush = new SolidColorBrush(lineColor),
            BorderThickness = GetInnerGridBorderThickness(ShiftTableGrid, row, col),
            Padding = new Thickness(0)
        };

        bool isDark = _state.Settings.ThemeMode == AppThemeMode.Dark;
        Border pill;
        if (isSpecialLeave && person.GetSpecialLeaveShiftType() is ShiftType specialSt)
        {
            var (l1, l2, bg, bd, fg) = ImageExportService.GetShiftColors(specialSt, null, isDark, _state.Settings);
            pill = CreateDraftPill(l1, _state.Settings.ShowHoursInTable ? l2 : null, bg, bd, fg, true);
        }
        else if (isKnownLeave)
        {
            var (l1, l2, bg, bd, fg) = ImageExportService.GetShiftColors(ShiftType.Off, null, isDark, _state.Settings);
            pill = CreateDraftPill(l1, _state.Settings.ShowHoursInTable ? l2 : null, bg, bd, fg, true);
        }
        else if (isKnownFull)
        {
            var (lbl, sub, bg, bd, fg) = ImageExportService.GetShiftColors(ShiftType.Full, null, isDark, _state.Settings);
            pill = CreateDraftPill(lbl, _state.Settings.ShowHoursInTable ? sub : null, bg, bd, fg, true);
        }
        else if (isKnownOvertime)
        {
            var (lbl, sub, bg, bd, fg) = ImageExportService.GetShiftColors(ShiftType.Overtime, null, isDark, _state.Settings);
            pill = CreateDraftPill(lbl, _state.Settings.ShowHoursInTable ? sub : null, bg, bd, fg, true);
        }
        else
        {
            Color bg = isDark ? Color.FromRgb(36, 39, 44) : Color.FromRgb(226, 232, 240);
            Color bd = isDark ? Color.FromRgb(54, 58, 66) : Color.FromRgb(176, 188, 207);
            Color fg = isDark ? Color.FromRgb(110, 119, 133) : Color.FromRgb(51, 65, 85);
            pill = CreateDraftPill(LocalizationService.T(Lang, "Bekliyor", "Pending"), null, bg, bd, fg, false);
        }

        cell.Child = pill;
        Grid.SetRow(cell, row);
        Grid.SetColumn(cell, col);
        ShiftTableGrid.Children.Add(cell);
    }

    private static Border CreateDraftPill(string text, string? subText, Color bg, Color border, Color fg, bool bold)
    {
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = 11.5,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            Foreground = new SolidColorBrush(fg),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        if (!string.IsNullOrEmpty(subText))
        {
            sp.Children.Add(new TextBlock
            {
                Text = subText,
                FontSize = 10,
                Foreground = new SolidColorBrush(fg),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0),
                Opacity = 0.92
            });
        }

        return new Border
        {
            Background = new SolidColorBrush(bg),
            BorderBrush = new SolidColorBrush(border),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(0),
            Padding = new Thickness(6, 7, 6, 7),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Child = sp
        };
    }

    private void AddSummaryCell(int row, int col, string text, Color rowBg, Color lineColor, bool accent)
    {
        var border = new Border
        {
            Background = new SolidColorBrush(rowBg),
            BorderBrush = new SolidColorBrush(lineColor),
            BorderThickness = GetInnerGridBorderThickness(ShiftTableGrid, row, col),
            Padding = new Thickness(6, 8, 6, 8)
        };
        var tb = new TextBlock
        {
            Text = text,
            FontSize = 11.5,
            FontWeight = accent ? FontWeights.Bold : FontWeights.Normal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        tb.SetResourceReference(TextBlock.ForegroundProperty, accent ? "AccentBrush" : "TextSecondaryBrush");
        border.Child = tb;
        Grid.SetRow(border, row);
        Grid.SetColumn(border, col);
        ShiftTableGrid.Children.Add(border);
    }

    private void UpdateHistoryTabTitle()
    {
        TabHistory.Content = LocalizationService.T(Lang, $"🗂 Geçmiş ({_history.Count})", $"🗂 History ({_history.Count})");
    }

    private void RenderHistoryList()
    {
        HistoryListPanel.Children.Clear();
        UpdateHistoryTabTitle();
        BtnClearAllHistory.IsEnabled = _history.Count > 0;

        if (_history.Count == 0)
        {
            var emptyCard = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(24)
            };
            emptyCard.SetResourceReference(Border.BackgroundProperty, "SubtleFillBrush");
            var tb = new TextBlock
            {
                Text = LocalizationService.T(
                    Lang,
                    "Henüz kaydedilmiş geçmiş shift bulunmuyor.",
                    "No saved shift history yet."),
                FontSize = 13,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            emptyCard.Child = tb;
            HistoryListPanel.Children.Add(emptyCard);
            return;
        }

        foreach (var item in _history)
        {
            var card = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 0, 8),
                Cursor = Cursors.Hand,
                ToolTip = LocalizationService.T(Lang, "Açmak için tıklayın", "Click to open")
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBgBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "CardBorderBrush");

            card.MouseEnter += (_, _) => card.SetResourceReference(Border.BackgroundProperty, "SurfaceHoverBrush");
            card.MouseLeave += (_, _) => card.SetResourceReference(Border.BackgroundProperty, "CardBgBrush");
            card.MouseLeftButtonUp += (_, _) => LoadScheduleFromHistory(item);

            var dock = new DockPanel();

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(actions, Dock.Right);

            var btnView = new Button
            {
                Content = LocalizationService.T(Lang, "Aç", "Open"),
                Style = (Style)FindResource("PrimaryButton"),
                Padding = new Thickness(12, 6, 12, 6),
                FontSize = 12,
                Margin = new Thickness(0, 0, 6, 0)
            };
            btnView.Click += (_, e) =>
            {
                e.Handled = true;
                LoadScheduleFromHistory(item);
            };
            actions.Children.Add(btnView);

            if (!string.IsNullOrEmpty(item.ImageFilePath) && File.Exists(item.ImageFilePath))
            {
                var btnImg = new Button
                {
                    Content = LocalizationService.T(Lang, "🖼 Görsel", "🖼 Image"),
                    Style = (Style)FindResource("SecondaryButton"),
                    Padding = new Thickness(10, 6, 10, 6),
                    FontSize = 12,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                btnImg.Click += (_, e) =>
                {
                    e.Handled = true;
                    OpenFileWithShell(item.ImageFilePath!);
                };
                actions.Children.Add(btnImg);
            }

            var btnDel = new Button
            {
                Content = "🗑",
                Style = (Style)FindResource("SecondaryButton"),
                Padding = new Thickness(9, 6, 9, 6),
                FontSize = 12,
                ToolTip = LocalizationService.T(Lang, "Kaydı sil", "Delete entry")
            };
            btnDel.Click += (_, e) =>
            {
                e.Handled = true;
                bool confirmed = AppDialogWindow.ShowConfirm(
                    this,
                    LocalizationService.T(Lang, "Kaydı Sil", "Delete Record"),
                    LocalizationService.T(Lang,
                        $"'{item.WeekDisplayLabel}' tarihli shift kaydı geçmişten silinsin mi?",
                        $"Delete shift record '{item.WeekDisplayLabel}' from history?"),
                    LocalizationService.T(Lang, "Sil", "Delete"),
                    LocalizationService.T(Lang, "İptal", "Cancel"),
                    AppDialogKind.Question);
                if (confirmed)
                {
                    _persistence.DeleteFromHistory(item.Id);
                    _history = _persistence.LoadHistory();
                    RenderHistoryList();
                    RefreshDynamicStatusAndRules();
                }
            };
            actions.Children.Add(btnDel);

            dock.Children.Add(actions);

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            string histLabel = WeekDateHelper.GetWeekDisplayLabel(item.WeekStartDate, Lang);
            string histRange = $"{WeekDateHelper.FormatFullDate(item.WeekStartDate, Lang)} - {WeekDateHelper.FormatFullDate(item.WeekEndDate, Lang)}";
            var titleTb = new TextBlock
            {
                Text = $"📅 {histLabel}   ({histRange})",
                FontSize = 14,
                FontWeight = FontWeights.Bold
            };
            titleTb.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            info.Children.Add(titleTb);

            string namesSummary = string.Join(", ", item.Rows.Select(r => r.PersonName));
            string staffWord = LocalizationService.T(Lang, "Kişi", "Staff");
            var subTb = new TextBlock
            {
                Text = $"👥 {item.Rows.Count} {staffWord} ({namesSummary})  •  🕒 {WeekDateHelper.FormatFullDate(item.CreatedAt, Lang)} {item.CreatedAt:HH:mm}",
                FontSize = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 3, 12, 0)
            };
            subTb.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondaryBrush");
            info.Children.Add(subTb);

            dock.Children.Add(info);
            card.Child = dock;
            HistoryListPanel.Children.Add(card);
        }
    }

    private void LoadScheduleFromHistory(WeeklySchedule item)
    {
        _state.CurrentSchedule = item;
        _state.TargetStartDate = item.WeekStartDate.Date;

        _isLoadingUi = true;
        DpStartDate.SelectedDate = _state.TargetStartDate;
        DpEndDate.SelectedDate = WeekDateHelper.GetWeekEnd(_state.TargetStartDate);
        _isLoadingUi = false;

        TabPlanner.IsChecked = true;
        ApplyLanguage();
        RefreshDynamicStatusAndRules();
        RenderShiftTable();
        ScheduleAutoSave();
    }

    private void BtnLanguage_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();

        var trItem = new MenuItem { Header = "TR" };
        trItem.Click += (_, _) => SetLanguage(AppLanguage.Tr);

        var enItem = new MenuItem { Header = "EN" };
        enItem.Click += (_, _) => SetLanguage(AppLanguage.En);

        menu.Items.Add(trItem);
        menu.Items.Add(enItem);

        menu.PlacementTarget = BtnLanguage;
        menu.IsOpen = true;
    }

    private void SetLanguage(AppLanguage lang)
    {
        if (_state.Settings.Language == lang) return;
        _state.Settings.Language = lang;
        ApplyLanguage();
        RefreshDynamicStatusAndRules();
        RenderShiftTable();
        RenderHistoryList();
        ScheduleAutoSave();
    }

    private void BtnTheme_Click(object sender, RoutedEventArgs e)
    {
        var next = _state.Settings.ThemeMode == AppThemeMode.Dark
            ? AppThemeMode.Light
            : AppThemeMode.Dark;
        _state.Settings.ThemeMode = next;
        ApplyTheme(next);
        RenderShiftTable();
        RenderHistoryList();
        ScheduleAutoSave();
    }

    private void ApplyTheme(AppThemeMode mode)
    {
        bool isDark = mode == AppThemeMode.Dark;
        string themeUri = isDark ? "themes/dark_theme.xaml" : "themes/light_theme.xaml";

        var merged = Application.Current?.Resources?.MergedDictionaries;
        if (merged != null)
        {
            var newThemeDict = new ResourceDictionary { Source = new Uri(themeUri, UriKind.Relative) };
            if (merged.Count > 0)
                merged[0] = newThemeDict;
            else
                merged.Add(newThemeDict);
        }

        WindowsThemeHelper.ApplyModernWindowChromeIfSupported(this, isDark);
        UpdateThemeButtonUi();
        UpdateLegendPillColors();
    }

    private void UpdateThemeButtonUi()
    {
        if (BtnTheme == null) return;
        bool isDark = _state.Settings.ThemeMode == AppThemeMode.Dark;
        BtnTheme.Content = isDark
            ? LocalizationService.T(Lang, "🌙 Koyu", "🌙 Dark")
            : LocalizationService.T(Lang, "☀ Açık", "☀ Light");
        BtnTheme.ToolTip = LocalizationService.T(Lang, "Tema: Koyu / Açık", "Theme: Dark / Light");
    }

    private void BtnSecretHeart_Click(object sender, RoutedEventArgs e)
    {
        _isGiftOpen = !_isGiftOpen;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        GiftMessagePill.BeginAnimation(WidthProperty, new DoubleAnimation
        {
            To = _isGiftOpen ? 104 : 0,
            Duration = TimeSpan.FromMilliseconds(240),
            EasingFunction = ease
        });
        GiftMessagePill.BeginAnimation(OpacityProperty, new DoubleAnimation
        {
            To = _isGiftOpen ? 1.0 : 0.0,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = ease
        });
    }

    private void ExpanderLayout_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        LeftTeamStack?.InvalidateMeasure();
        LeftHoursFullStack?.InvalidateMeasure();
        UpdateLayout();
    }

    private void LeftSubTab_Changed(object sender, RoutedEventArgs e)
    {
        if (PanelLeftTeam == null || PanelLeftHoursFull == null) return;
        if (SubTabHoursFull.IsChecked == true)
        {
            PanelLeftTeam.Visibility = Visibility.Collapsed;
            PanelLeftHoursFull.Visibility = Visibility.Visible;
        }
        else
        {
            PanelLeftHoursFull.Visibility = Visibility.Collapsed;
            PanelLeftTeam.Visibility = Visibility.Visible;
        }
        UpdateLayout();
    }

    private void BtnAddPerson_Click(object sender, RoutedEventArgs e)
    {
        if (_state.People.Count >= 50) return;
        string prefix = LocalizationService.T(Lang, "Personel", "Staff");
        _state.People.Add(new PersonConfig
        {
            Name = $"{prefix} {_state.People.Count + 1}",
            LeaveMode = LeaveMode.Random
        });
        RebuildPersonRows();
        RebuildMainFullDaySelectors();
        RebuildMainOvertimeDaySelectors();
        OnInputsChanged(invalidateSchedule: true);
    }

    private void QuickLeaveOption_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;

        _isLoadingUi = true;
        if (sender == ChkBulkLastDay)
        {
            _state.Settings.BulkLastDayLeave = ChkBulkLastDay.IsChecked == true;
            ChkNoLeaveAll.IsChecked = _state.Settings.NoLeaveForAll;
        }
        else if (sender == ChkNoLeaveAll)
        {
            _state.Settings.NoLeaveForAll = ChkNoLeaveAll.IsChecked == true;
            ChkBulkLastDay.IsChecked = _state.Settings.BulkLastDayLeave;
        }
        _isLoadingUi = false;

        RebuildPersonRows();
        OnInputsChanged(invalidateSchedule: true);
    }

    private void BtnAllRandomLeave_Click(object sender, RoutedEventArgs e)
    {
        _isLoadingUi = true;
        _state.Settings.BulkLastDayLeave = false;
        _state.Settings.NoLeaveForAll = false;
        ChkBulkLastDay.IsChecked = false;
        ChkNoLeaveAll.IsChecked = false;
        foreach (var p in _state.People)
            p.LeaveMode = LeaveMode.Random;
        _isLoadingUi = false;

        RebuildPersonRows();
        OnInputsChanged(invalidateSchedule: true);
    }

    private void CmbQuickLeaveScope_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || CmbQuickLeaveScope.SelectedIndex < 0) return;
        _state.Settings.RandomLeaveScope = (RandomLeaveScope)CmbQuickLeaveScope.SelectedIndex;
        OnInputsChanged(invalidateSchedule: true);
    }

    private void ChkEnableFullMain_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        bool enabled = ChkEnableFullMain.IsChecked == true;
        _state.Settings.EnableFullShifts = enabled;
        MainFullDaysContainer.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        LeftHoursFullStack.InvalidateMeasure();
        UpdateLayout();
        OnInputsChanged(invalidateSchedule: true);
    }

    private void BtnClearMainFull_Click(object sender, RoutedEventArgs e)
    {
        _state.Settings.FullPersonIdByDay = CustomizationSettings.NormalizeFullList(null);
        _state.Settings.FullPersonIdsByDay = CustomizationSettings.CreateEmptyDayPersonLists();
        RebuildMainFullDaySelectors();
        OnInputsChanged(invalidateSchedule: true);
    }

    private void ChkEnableOvertimeMain_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        bool enabled = ChkEnableOvertimeMain.IsChecked == true;
        _state.Settings.EnableOvertimeShifts = enabled;
        MainOvertimeDaysContainer.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        LeftHoursFullStack.InvalidateMeasure();
        UpdateLayout();
        OnInputsChanged(invalidateSchedule: true);
    }

    private void BtnClearMainOvertime_Click(object sender, RoutedEventArgs e)
    {
        _state.Settings.OvertimePersonIdsByDay = CustomizationSettings.CreateEmptyDayPersonLists();
        RebuildMainOvertimeDaySelectors();
        OnInputsChanged(invalidateSchedule: true);
    }

    private void MainHourCombo_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi) return;

        ReadTimeCombo(_state.Settings.MorningTime, MainMorningSH, MainMorningSM, MainMorningEH, MainMorningEM);
        ReadTimeCombo(_state.Settings.MidTime, MainMidSH, MainMidSM, MainMidEH, MainMidEM);
        ReadTimeCombo(_state.Settings.EveningTime, MainEveningSH, MainEveningSM, MainEveningEH, MainEveningEM);
        ReadTimeCombo(_state.Settings.NightTime, MainNightSH, MainNightSM, MainNightEH, MainNightEM);
        ReadTimeCombo(_state.Settings.FullTime, MainFullSH, MainFullSM, MainFullEH, MainFullEM);
        ReadTimeCombo(_state.Settings.OvertimeTime, MainOvertimeSH, MainOvertimeSM, MainOvertimeEH, MainOvertimeEM);

        UpdateLegendTexts();
        RefreshDynamicStatusAndRules();
        ScheduleAutoSave();
    }

    private void SyncMainDistributionFromSettings()
    {
        bool prev = _isLoadingUi;
        _isLoadingUi = true;

        ChkMainDistCustomization.IsChecked = _state.Settings.EnableDistributionCustomization;
        MainDistContainer.Visibility = _state.Settings.EnableDistributionCustomization ? Visibility.Visible : Visibility.Collapsed;
        ChkMainTwoWorkerPreferEvening.IsChecked = _state.Settings.TwoWorkerPreferEvening;

        RefreshMainDailyCountRanges();
        RefreshMainMandatoryShiftCombo();
        RefreshMainOverflowShiftCombo();

        _isLoadingUi = prev;
    }

    private void RefreshMainDailyCountRanges()
    {
        if (CmbMainDailyMorning == null) return;
        bool prev = _isLoadingUi;
        _isLoadingUi = true;

        int teamCount = Math.Clamp(_state.People.Count, 3, 50);
        var countList = Enumerable.Range(0, teamCount + 1).ToList();

        CmbMainDailyMorning.ItemsSource = countList;
        CmbMainDailyMid.ItemsSource = countList;
        CmbMainDailyEvening.ItemsSource = countList;
        CmbMainDailyNight.ItemsSource = countList;
        CmbMainDailyFull.ItemsSource = countList;
        CmbMainDailyOvertime.ItemsSource = countList;

        _state.Settings.DailyMorningCount = Math.Clamp(_state.Settings.DailyMorningCount, 0, teamCount);
        _state.Settings.DailyMidCount = Math.Clamp(_state.Settings.DailyMidCount, 0, teamCount);
        _state.Settings.DailyEveningCount = Math.Clamp(_state.Settings.DailyEveningCount, 0, teamCount);
        _state.Settings.DailyNightCount = Math.Clamp(_state.Settings.DailyNightCount, 0, teamCount);
        _state.Settings.DailyFullCount = Math.Clamp(_state.Settings.DailyFullCount, 0, teamCount);
        _state.Settings.DailyOvertimeCount = Math.Clamp(_state.Settings.DailyOvertimeCount, 0, teamCount);

        CmbMainDailyMorning.SelectedItem = _state.Settings.DailyMorningCount;
        CmbMainDailyMid.SelectedItem = _state.Settings.DailyMidCount;
        CmbMainDailyEvening.SelectedItem = _state.Settings.DailyEveningCount;
        CmbMainDailyNight.SelectedItem = _state.Settings.DailyNightCount;
        CmbMainDailyFull.SelectedItem = _state.Settings.DailyFullCount;
        CmbMainDailyOvertime.SelectedItem = _state.Settings.DailyOvertimeCount;

        _isLoadingUi = prev;
    }

    private void RefreshMainMandatoryShiftCombo()
    {
        if (CmbMainMandatoryShift == null) return;
        bool prev = _isLoadingUi;
        _isLoadingUi = true;

        var types = new[] { ShiftType.Morning, ShiftType.Mid, ShiftType.Evening, ShiftType.Night, ShiftType.Full };
        CmbMainMandatoryShift.Items.Clear();
        int selIdx = 0;
        for (int i = 0; i < types.Length; i++)
        {
            CmbMainMandatoryShift.Items.Add(LocalizationService.GetShiftLabel(types[i], Lang, false, _state.Settings));
            if (types[i] == _state.Settings.MandatoryShiftType)
                selIdx = i;
        }
        CmbMainMandatoryShift.SelectedIndex = selIdx;
        _isLoadingUi = prev;
    }

    private void RefreshMainOverflowShiftCombo()
    {
        if (CmbMainOverflowShift == null) return;
        bool prev = _isLoadingUi;
        _isLoadingUi = true;

        var types = new[] { ShiftType.Evening, ShiftType.Mid, ShiftType.Morning, ShiftType.Night, ShiftType.Overtime };
        CmbMainOverflowShift.Items.Clear();
        int selIdx = 0;
        for (int i = 0; i < types.Length; i++)
        {
            CmbMainOverflowShift.Items.Add(LocalizationService.GetShiftLabel(types[i], Lang, false, _state.Settings));
            if (types[i] == _state.Settings.OverflowShiftType)
                selIdx = i;
        }
        CmbMainOverflowShift.SelectedIndex = selIdx;
        _isLoadingUi = prev;
    }

    private void ChkMainDistCustomization_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        bool enabled = ChkMainDistCustomization.IsChecked == true;
        _state.Settings.EnableDistributionCustomization = enabled;
        MainDistContainer.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        LeftHoursFullStack.InvalidateMeasure();
        UpdateLayout();
        OnInputsChanged(invalidateSchedule: true);
    }

    private void MainDailyCount_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi) return;
        if (CmbMainDailyMorning.SelectedItem is int m) _state.Settings.DailyMorningCount = m;
        if (CmbMainDailyMid.SelectedItem is int mid) _state.Settings.DailyMidCount = mid;
        if (CmbMainDailyEvening.SelectedItem is int ev) _state.Settings.DailyEveningCount = ev;
        if (CmbMainDailyNight.SelectedItem is int ng) _state.Settings.DailyNightCount = ng;
        if (CmbMainDailyFull.SelectedItem is int fl) _state.Settings.DailyFullCount = fl;
        if (CmbMainDailyOvertime.SelectedItem is int ot) _state.Settings.DailyOvertimeCount = ot;
        OnInputsChanged(invalidateSchedule: true);
    }

    private void CmbMainMandatoryShift_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || CmbMainMandatoryShift.SelectedIndex < 0) return;
        var types = new[] { ShiftType.Morning, ShiftType.Mid, ShiftType.Evening, ShiftType.Night, ShiftType.Full };
        _state.Settings.MandatoryShiftType = types[Math.Clamp(CmbMainMandatoryShift.SelectedIndex, 0, types.Length - 1)];
        OnInputsChanged(invalidateSchedule: true);
    }

    private void CmbMainOverflowShift_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || CmbMainOverflowShift.SelectedIndex < 0) return;
        var types = new[] { ShiftType.Evening, ShiftType.Mid, ShiftType.Morning, ShiftType.Night, ShiftType.Overtime };
        _state.Settings.OverflowShiftType = types[Math.Clamp(CmbMainOverflowShift.SelectedIndex, 0, types.Length - 1)];
        OnInputsChanged(invalidateSchedule: true);
    }

    private void ChkMainTwoWorkerPreferEvening_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _state.Settings.TwoWorkerPreferEvening = ChkMainTwoWorkerPreferEvening.IsChecked == true;
        OnInputsChanged(invalidateSchedule: true);
    }

    private void UpdateSaveFolderUi()
    {
        TxtSaveLabel.Text = LocalizationService.T(Lang, "📁 Kayıt Konumu", "📁 Save Location");
        SaveLocationCard.ToolTip = _state.SaveFolderPath;
        TxtSaveLabel.ToolTip = _state.SaveFolderPath;

        if (_state.HasUserChosenSaveFolder)
        {
            BtnSelectFolder.Content = LocalizationService.T(Lang, "Seçildi", "Selected");
            BtnSelectFolder.SetResourceReference(Control.BackgroundProperty, "SuccessBgBrush");
            BtnSelectFolder.BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129));
            BtnSelectFolder.SetResourceReference(Control.ForegroundProperty, "SuccessTextBrush");
        }
        else
        {
            BtnSelectFolder.Content = LocalizationService.T(Lang, "Seç", "Select");
            BtnSelectFolder.SetResourceReference(Control.BackgroundProperty, "ErrorBgBrush");
            BtnSelectFolder.SetResourceReference(Control.BorderBrushProperty, "ErrorBorderBrush");
            BtnSelectFolder.SetResourceReference(Control.ForegroundProperty, "ErrorTextBrush");
        }
    }

    private void BtnSelectFolder_Click(object sender, RoutedEventArgs e) => PromptAndSelectSaveFolder();

    private bool PromptAndSelectSaveFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = LocalizationService.T(Lang, "Shift görsellerinin kaydedileceği klasörü seçin", "Select folder to save shift images"),
            InitialDirectory = Directory.Exists(_state.SaveFolderPath)
                ? _state.SaveFolderPath
                : PersistenceService.GetDefaultSaveFolder()
        };

        if (dialog.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
        {
            _state.SaveFolderPath = dialog.FolderName;
            _state.HasUserChosenSaveFolder = true;
            UpdateSaveFolderUi();
            ScheduleAutoSave();
            return true;
        }
        return false;
    }

    private void BtnOpenFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_state.SaveFolderPath);
            Process.Start(new ProcessStartInfo
            {
                FileName = _state.SaveFolderPath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            AppDialogWindow.ShowInfo(
                this,
                LocalizationService.T(Lang, "Hata", "Error"),
                LocalizationService.T(Lang, $"Klasör açılamadı: {ex.Message}", $"Could not open folder: {ex.Message}"),
                LocalizationService.T(Lang, "Tamam", "OK"),
                AppDialogKind.Error);
        }
    }

    private void UpdateDateRangeToggleUi()
    {
        if (_state.HasUserSelectedDate)
        {
            BtnDateRangeToggle.Content = LocalizationService.T(Lang, "📅 Tarih Seçildi", "📅 Date Selected");
            BtnDateRangeToggle.SetResourceReference(Control.BackgroundProperty, "SuccessBgBrush");
            BtnDateRangeToggle.BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129));
            BtnDateRangeToggle.SetResourceReference(Control.ForegroundProperty, "SuccessTextBrush");
        }
        else
        {
            BtnDateRangeToggle.Content = LocalizationService.T(Lang, "📅 Tarih Seçiniz", "📅 Select Date");
            BtnDateRangeToggle.ClearValue(Control.BackgroundProperty);
            BtnDateRangeToggle.ClearValue(Control.BorderBrushProperty);
            BtnDateRangeToggle.ClearValue(Control.ForegroundProperty);
        }
    }

    private void BtnDateRangeToggle_Click(object sender, RoutedEventArgs e)
    {
        DatePickerPopup.IsOpen = !DatePickerPopup.IsOpen;
    }

    private void BtnPrevWeek_Click(object sender, RoutedEventArgs e) =>
        SetTargetWeekStart(_state.TargetStartDate.AddDays(-7), markSelected: true);

    private void BtnNextWeek_Click(object sender, RoutedEventArgs e) =>
        SetTargetWeekStart(_state.TargetStartDate.AddDays(7), markSelected: true);

    private void DpStartDate_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || !DpStartDate.SelectedDate.HasValue) return;
        SetTargetWeekStart(DpStartDate.SelectedDate.Value, markSelected: true);
    }

    private void DpEndDate_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingUi || !DpEndDate.SelectedDate.HasValue) return;
        SetTargetWeekStart(DpEndDate.SelectedDate.Value.AddDays(-6), markSelected: true);
    }

    private void SetTargetWeekStart(DateTime startDate, bool markSelected = false)
    {
        _isLoadingUi = true;
        if (markSelected) _state.HasUserSelectedDate = true;
        _state.TargetStartDate = startDate.Date;
        DpStartDate.SelectedDate = _state.TargetStartDate;
        DpEndDate.SelectedDate = WeekDateHelper.GetWeekEnd(_state.TargetStartDate);
        ApplyLanguage();
        _isLoadingUi = false;

        OnInputsChanged(invalidateSchedule: true);
    }

    private void NavTab_Changed(object sender, RoutedEventArgs e)
    {
        if (PanelPlanner == null || PanelHistory == null) return;
        if (TabHistory.IsChecked == true)
        {
            PanelPlanner.Visibility = Visibility.Collapsed;
            PanelHistory.Visibility = Visibility.Visible;
            RenderHistoryList();
        }
        else
        {
            PanelHistory.Visibility = Visibility.Collapsed;
            PanelPlanner.Visibility = Visibility.Visible;
        }
    }

    private void BtnClearAllHistory_Click(object sender, RoutedEventArgs e)
    {
        bool confirmed = AppDialogWindow.ShowConfirm(
            this,
            LocalizationService.T(Lang, "Tüm Geçmişi Temizle", "Clear All History"),
            LocalizationService.T(
                Lang,
                "Tüm geçmiş shift kayıtları kalıcı olarak silinecek. Onaylıyor musunuz?",
                "All shift history records will be permanently deleted. Are you sure?"),
            LocalizationService.T(Lang, "Tümünü Sil", "Delete All"),
            LocalizationService.T(Lang, "İptal", "Cancel"),
            AppDialogKind.Warning);

        if (!confirmed) return;

        _persistence.ClearAllHistory();
        _history = _persistence.LoadHistory();
        RenderHistoryList();
        RefreshDynamicStatusAndRules();
    }

    private void BtnCustomize_Click(object sender, RoutedEventArgs e)
    {
        var previousSettings = _state.Settings.Clone();
        var dlg = new CustomizeWindow(_state.Settings, _state.People, _state.TargetStartDate, _latestUpdateCheck) { Owner = this };
        if (dlg.ShowDialog() == true)
        {
            _state.Settings = dlg.WorkingSettings;
            bool invalidateSchedule = HasScheduleAffectingChanges(previousSettings, _state.Settings);
            if (!invalidateSchedule && _state.CurrentSchedule != null)
            {
                _state.CurrentSchedule.ShowHoursInTable = _state.Settings.ShowHoursInTable;
                _state.CurrentSchedule.ShowSummaryColumns = _state.Settings.ShowSummaryColumns;
            }
            SyncUiFromState();
            ApplyTheme(_state.Settings.ThemeMode);
            ApplyLanguage();
            OnInputsChanged(invalidateSchedule: invalidateSchedule);
        }
    }

    private static bool HasScheduleAffectingChanges(CustomizationSettings a, CustomizationSettings b)
    {
        if (a.EnableLeaveCustomization != b.EnableLeaveCustomization ||
            a.BulkLastDayLeave != b.BulkLastDayLeave ||
            a.NoLeaveForAll != b.NoLeaveForAll ||
            a.RandomLeaveScope != b.RandomLeaveScope ||
            a.AllowLeaveOverlap != b.AllowLeaveOverlap ||
            a.EnableFullShifts != b.EnableFullShifts ||
            a.EnableOvertimeShifts != b.EnableOvertimeShifts ||
            a.EnableDistributionCustomization != b.EnableDistributionCustomization ||
            a.DailyMorningCount != b.DailyMorningCount ||
            a.DailyMidCount != b.DailyMidCount ||
            a.DailyEveningCount != b.DailyEveningCount ||
            a.DailyNightCount != b.DailyNightCount ||
            a.DailyFullCount != b.DailyFullCount ||
            a.DailyOvertimeCount != b.DailyOvertimeCount ||
            a.MandatoryShiftType != b.MandatoryShiftType ||
            a.OverflowShiftType != b.OverflowShiftType ||
            a.TwoWorkerPreferEvening != b.TwoWorkerPreferEvening ||
            a.EnableRuleBeforeAfterLeave != b.EnableRuleBeforeAfterLeave ||
            a.EnableFairEarlyDistribution != b.EnableFairEarlyDistribution ||
            a.EnableHistoryComparison != b.EnableHistoryComparison ||
            a.AllowHistoryRelaxation != b.AllowHistoryRelaxation ||
            a.AvoidNightToMorning != b.AvoidNightToMorning ||
            a.MaxConsecutiveMorning != b.MaxConsecutiveMorning ||
            a.MaxConsecutiveEvening != b.MaxConsecutiveEvening)
        {
            return true;
        }

        if (!AreDayPersonListsEqual(a.FullPersonIdsByDay, b.FullPersonIdsByDay) ||
            !AreDayPersonListsEqual(a.OvertimePersonIdsByDay, b.OvertimePersonIdsByDay))
        {
            return true;
        }

        return false;
    }

    private static bool AreDayPersonListsEqual(List<List<string>>? left, List<List<string>>? right)
    {
        if (ReferenceEquals(left, right)) return true;
        if (left == null || right == null || left.Count != right.Count) return false;
        for (int i = 0; i < left.Count; i++)
        {
            var l = left[i] ?? new List<string>();
            var r = right[i] ?? new List<string>();
            if (l.Count != r.Count || !l.SequenceEqual(r, StringComparer.Ordinal))
                return false;
        }
        return true;
    }

    private void BtnGenerate_Click(object sender, RoutedEventArgs e)
    {
        bool folderMissing = !_state.HasUserChosenSaveFolder
            || string.IsNullOrWhiteSpace(_state.SaveFolderPath)
            || !Directory.Exists(_state.SaveFolderPath);

        if (folderMissing)
        {
            bool selectNow = AppDialogWindow.ShowConfirm(
                this,
                LocalizationService.T(Lang, "Kayıt Konumu Seçilmedi", "No Save Folder Selected"),
                LocalizationService.T(
                    Lang,
                    "Kayıt konumunuz bulunmuyor; ilk önce onu seçmelisiniz.\n\nKayıt klasörünü seçmek için sağ alttaki butona tıklayınız.",
                    "You don't have a save folder selected yet; you must select one first.\n\nClick the button at the bottom right to choose a save folder."),
                LocalizationService.T(Lang, "📁 Kayıt Konumu Seç", "📁 Select Save Folder"),
                LocalizationService.T(Lang, "İPTAL", "CANCEL"),
                AppDialogKind.Warning);

            if (!selectNow) return;
            if (!PromptAndSelectSaveFolder()) return;
        }

        var confirmDlg = new DateConfirmWindow(Lang, _state.TargetStartDate, _state.SaveFolderPath) { Owner = this };
        confirmDlg.ShowDialog();

        if (confirmDlg.ResultAction == DateConfirmAction.Cancel) return;
        if (confirmDlg.ResultAction == DateConfirmAction.Edit)
        {
            DatePickerPopup.IsOpen = true;
            return;
        }

        _state.HasUserSelectedDate = true;
        UpdateDateRangeToggleUi();

        var result = _generator.Generate(_state.People, _state.TargetStartDate, _state.Settings, _history);
        if (!result.Success || result.Schedule == null)
        {
            AppDialogWindow.ShowInfo(
                this,
                LocalizationService.T(Lang, "Uyarı", "Warning"),
                result.ErrorMessage ?? LocalizationService.T(Lang, "Shift oluşturulamadı.", "Could not generate shift."),
                LocalizationService.T(Lang, "Tamam", "OK"),
                AppDialogKind.Warning);
            return;
        }

        var schedule = result.Schedule;

        try
        {
            string imgPath = _exporter.ExportScheduleImage(schedule, _state.SaveFolderPath, _state.Settings.ExportFormat, _state.Settings.ThemeMode);
            schedule.ImageFilePath = imgPath;
        }
        catch (Exception ex)
        {
            AppDialogWindow.ShowInfo(
                this,
                LocalizationService.T(Lang, "Görsel Kayıt Hatası", "Image Export Error"),
                LocalizationService.T(Lang, $"Shift oluşturuldu ancak görsel kaydedilemedi:\n{ex.Message}", $"Schedule created but image could not be saved:\n{ex.Message}"),
                LocalizationService.T(Lang, "Tamam", "OK"),
                AppDialogKind.Warning);
        }

        _state.CurrentSchedule = schedule;
        _persistence.SaveToHistory(schedule);
        _history = _persistence.LoadHistory();

        TabPlanner.IsChecked = true;
        RefreshDynamicStatusAndRules();
        RenderShiftTable();
        RenderHistoryList();
        PerformAutoSave();
    }

    private void BtnOpenExportedImage_Click(object sender, RoutedEventArgs e)
    {
        string? path = _state.CurrentSchedule?.ImageFilePath;
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
            OpenFileWithShell(path);
    }

    private void BtnReExportImage_Click(object sender, RoutedEventArgs e)
    {
        if (_state.CurrentSchedule == null) return;

        var menu = new ContextMenu();

        var pngItem = new MenuItem { Header = "PNG (.png)" };
        pngItem.Click += (_, _) => ExportCurrentScheduleWithFormat(ImageExportFormat.Png);

        var jpgItem = new MenuItem { Header = "JPG (.jpg)" };
        jpgItem.Click += (_, _) => ExportCurrentScheduleWithFormat(ImageExportFormat.Jpg);

        menu.Items.Add(pngItem);
        menu.Items.Add(jpgItem);

        menu.PlacementTarget = BtnReExportImage;
        menu.IsOpen = true;
    }

    private void BtnSignatureForm_Click(object sender, RoutedEventArgs e)
    {
        var schedule = _state.CurrentSchedule;
        if (schedule == null) return;

        var (orientationChoice, signatureNote) = AppDialogWindow.ShowChoiceWithOptionalNote(
            this,
            LocalizationService.T(Lang, "İmza ve Kabul Formu", "Signature & Acceptance Form"),
            LocalizationService.T(
                Lang,
                "İmza ve kabul formu PDF olarak hazırlanacaktır.\nLütfen sayfa yönünü seçin:",
                "The signature & acceptance form will be generated as a PDF.\nPlease choose the page orientation:"),
            LocalizationService.T(Lang, "Yatay (A4)", "Landscape (A4)"),
            LocalizationService.T(Lang, "Dikey (A4)", "Portrait (A4)"),
            LocalizationService.T(Lang, "Açıklama eklemek ister misiniz?", "Would you like to add a note?"),
            AppDialogKind.Question,
            cancelText: LocalizationService.T(Lang, "İptal", "Cancel"));

        if (orientationChoice == null) return;
        bool isLandscape = orientationChoice.Value;

        try
        {
            string targetFolder = string.IsNullOrWhiteSpace(_state.SaveFolderPath)
                ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                : _state.SaveFolderPath;

            string pdfPath = _signaturePdfService.ExportSignatureFormPdf(schedule, targetFolder, isLandscape, Lang, signatureNote);

            bool openNow = AppDialogWindow.ShowConfirm(
                this,
                LocalizationService.T(Lang, "Başarılı", "Success"),
                LocalizationService.T(Lang, $"İmza ve kabul formu kaydedildi:\n{pdfPath}", $"Signature & acceptance form saved:\n{pdfPath}"),
                LocalizationService.T(Lang, "PDF'i Aç", "Open PDF"),
                LocalizationService.T(Lang, "Tamam", "OK"),
                AppDialogKind.Info);

            if (openNow)
                OpenFileWithShell(pdfPath);
        }
        catch (Exception ex)
        {
            AppDialogWindow.ShowInfo(
                this,
                LocalizationService.T(Lang, "Hata", "Error"),
                LocalizationService.T(Lang, $"İmza formu oluşturulamadı: {ex.Message}", $"Could not create signature form: {ex.Message}"),
                LocalizationService.T(Lang, "Tamam", "OK"),
                AppDialogKind.Error);
        }
    }

    private void ExportCurrentScheduleWithFormat(ImageExportFormat format)
    {
        if (_state.CurrentSchedule == null) return;
        try
        {
            _state.CurrentSchedule.ShowHoursInTable = _state.Settings.ShowHoursInTable;
            _state.CurrentSchedule.ShowSummaryColumns = _state.Settings.ShowSummaryColumns;
            _state.CurrentSchedule.Language = Lang;
            _state.CurrentSchedule.MorningTime = _state.Settings.MorningTime.Clone();
            _state.CurrentSchedule.MidTime = _state.Settings.MidTime.Clone();
            _state.CurrentSchedule.EveningTime = _state.Settings.EveningTime.Clone();
            _state.CurrentSchedule.NightTime = _state.Settings.NightTime.Clone();
            _state.CurrentSchedule.FullTime = _state.Settings.FullTime.Clone();
            _state.CurrentSchedule.OvertimeTime = _state.Settings.OvertimeTime.Clone();
            _state.CurrentSchedule.MorningColorKey = _state.Settings.MorningColorKey;
            _state.CurrentSchedule.MidColorKey = _state.Settings.MidColorKey;
            _state.CurrentSchedule.EveningColorKey = _state.Settings.EveningColorKey;
            _state.CurrentSchedule.NightColorKey = _state.Settings.NightColorKey;
            _state.CurrentSchedule.FullColorKey = _state.Settings.FullColorKey;
            _state.CurrentSchedule.OvertimeColorKey = _state.Settings.OvertimeColorKey;
            _state.CurrentSchedule.OffColorKey = _state.Settings.OffColorKey;
            _state.CurrentSchedule.AnnualLeaveColorKey = _state.Settings.AnnualLeaveColorKey;
            _state.CurrentSchedule.PaidLeaveColorKey = _state.Settings.PaidLeaveColorKey;
            _state.CurrentSchedule.UnpaidLeaveColorKey = _state.Settings.UnpaidLeaveColorKey;
            _state.CurrentSchedule.CustomMorningLabel = _state.Settings.CustomMorningLabel;
            _state.CurrentSchedule.CustomMidLabel = _state.Settings.CustomMidLabel;
            _state.CurrentSchedule.CustomEveningLabel = _state.Settings.CustomEveningLabel;
            _state.CurrentSchedule.CustomNightLabel = _state.Settings.CustomNightLabel;
            _state.CurrentSchedule.CustomFullLabel = _state.Settings.CustomFullLabel;
            _state.CurrentSchedule.CustomOvertimeLabel = _state.Settings.CustomOvertimeLabel;
            _state.CurrentSchedule.CustomOffLabel = _state.Settings.CustomOffLabel;
            _state.CurrentSchedule.CustomAnnualLeaveLabel = _state.Settings.CustomAnnualLeaveLabel;
            _state.CurrentSchedule.CustomPaidLeaveLabel = _state.Settings.CustomPaidLeaveLabel;
            _state.CurrentSchedule.CustomUnpaidLeaveLabel = _state.Settings.CustomUnpaidLeaveLabel;

            string imgPath = _exporter.ExportScheduleImage(_state.CurrentSchedule, _state.SaveFolderPath, format, _state.Settings.ThemeMode);
            _state.CurrentSchedule.ImageFilePath = imgPath;
            RenderShiftTable();
            PerformAutoSave();
            AppDialogWindow.ShowInfo(
                this,
                LocalizationService.T(Lang, "Başarılı", "Success"),
                LocalizationService.T(Lang, $"Görsel kaydedildi:\n{imgPath}", $"Image saved:\n{imgPath}"),
                LocalizationService.T(Lang, "Tamam", "OK"),
                AppDialogKind.Info);
        }
        catch (Exception ex)
        {
            AppDialogWindow.ShowInfo(
                this,
                LocalizationService.T(Lang, "Hata", "Error"),
                LocalizationService.T(Lang, $"Görsel aktarılamadı: {ex.Message}", $"Could not export image: {ex.Message}"),
                LocalizationService.T(Lang, "Tamam", "OK"),
                AppDialogKind.Error);
        }
    }

    private void OpenFileWithShell(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            AppDialogWindow.ShowInfo(
                this,
                LocalizationService.T(Lang, "Hata", "Error"),
                ex.Message,
                LocalizationService.T(Lang, "Tamam", "OK"),
                AppDialogKind.Error);
        }
    }
}
