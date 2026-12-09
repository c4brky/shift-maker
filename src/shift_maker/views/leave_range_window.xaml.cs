// created by c4brky
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using ShiftMaker.Helpers;
using ShiftMaker.Models;
using ShiftMaker.Services;

namespace ShiftMaker.Views;

public partial class LeaveRangeWindow : Window
{
    private readonly AppLanguage _lang;
    private bool _isUpdating;

    public DateTime SelectedStart { get; private set; }
    public DateTime SelectedEnd { get; private set; }

    public LeaveRangeWindow(
        AppLanguage lang,
        string personName,
        LeaveMode leaveMode,
        DateTime defaultWeekStart,
        DateTime? existingStart,
        DateTime? existingEnd)
    {
        InitializeComponent();
        _lang = lang;

        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyModernWindowChromeIfSupported(this, WindowsThemeHelper.IsCurrentAppDarkTheme());

        SelectedStart = (existingStart ?? defaultWeekStart).Date;
        SelectedEnd = (existingEnd ?? SelectedStart).Date;
        if (SelectedEnd < SelectedStart) SelectedEnd = SelectedStart;

        ApplyLanguage(personName, leaveMode);

        _isUpdating = true;
        DpRangeStart.SelectedDate = SelectedStart;
        DpRangeEnd.SelectedDate = SelectedEnd;
        UpdateDayCountDisplay();
        _isUpdating = false;
    }

    private void ApplyLanguage(string personName, LeaveMode mode)
    {
        string modeLabel = mode switch
        {
            LeaveMode.AnnualLeave => LocalizationService.T(_lang, "Senelik İzin", "Annual Leave"),
            LeaveMode.PaidLeave => LocalizationService.T(_lang, "Ücretli İzin", "Paid Leave"),
            LeaveMode.UnpaidLeave => LocalizationService.T(_lang, "Ücretsiz İzin", "Unpaid Leave"),
            _ => LocalizationService.T(_lang, "İzin", "Leave")
        };

        Title = LocalizationService.T(_lang, "İzin Tarih Aralığı", "Leave Date Range");
        var pickerLang = XmlLanguage.GetLanguage(_lang == AppLanguage.En ? "en-US" : "tr-TR");
        DpRangeStart.Language = pickerLang;
        DpRangeEnd.Language = pickerLang;
        TxtHeader.Text = LocalizationService.T(_lang, "İzin Tarih Aralığı Seçimi", "Select Leave Date Range");
        TxtPersonSub.Text = $"{(string.IsNullOrWhiteSpace(personName) ? "-" : personName.Trim())}  •  {modeLabel}";
        LblStart.Text = LocalizationService.T(_lang, "Başlangıç Tarihi", "Start Date");
        LblEnd.Text = LocalizationService.T(_lang, "Bitiş Tarihi", "End Date");
        LblDays.Text = LocalizationService.T(_lang, "İzin Süresi (Gün):", "Duration (Days):");
        BtnCancel.Content = LocalizationService.T(_lang, "İptal", "Cancel");
        BtnSave.Content = LocalizationService.T(_lang, "✓ Kaydet", "✓ Save");
    }

    private void UpdateDayCountDisplay()
    {
        int days = Math.Max(1, (SelectedEnd.Date - SelectedStart.Date).Days + 1);
        TxtDayCount.Text = days.ToString();
        TxtSummaryDays.Text = LocalizationService.T(_lang, $"{days} gün", $"{days} day(s)");
    }

    private void DpRangeStart_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isUpdating || !DpRangeStart.SelectedDate.HasValue) return;
        _isUpdating = true;

        int prevDays = Math.Max(1, (SelectedEnd.Date - SelectedStart.Date).Days + 1);
        SelectedStart = DpRangeStart.SelectedDate.Value.Date;
        SelectedEnd = SelectedStart.AddDays(prevDays - 1);
        DpRangeEnd.SelectedDate = SelectedEnd;
        UpdateDayCountDisplay();

        _isUpdating = false;
    }

    private void DpRangeEnd_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isUpdating || !DpRangeEnd.SelectedDate.HasValue) return;
        _isUpdating = true;

        SelectedEnd = DpRangeEnd.SelectedDate.Value.Date;
        if (SelectedEnd < SelectedStart)
        {
            SelectedStart = SelectedEnd;
            DpRangeStart.SelectedDate = SelectedStart;
        }
        UpdateDayCountDisplay();

        _isUpdating = false;
    }

    private void TxtDayCount_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isUpdating) return;
        if (!int.TryParse(TxtDayCount.Text.Trim(), out int days) || days < 1) return;
        days = Math.Clamp(days, 1, 365);

        _isUpdating = true;
        SelectedEnd = SelectedStart.AddDays(days - 1);
        DpRangeEnd.SelectedDate = SelectedEnd;
        TxtSummaryDays.Text = LocalizationService.T(_lang, $"{days} gün", $"{days} day(s)");
        _isUpdating = false;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedEnd < SelectedStart)
            SelectedEnd = SelectedStart;

        DialogResult = true;
        Close();
    }
}
