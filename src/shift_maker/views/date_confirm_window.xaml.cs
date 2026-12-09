// created by c4brky
using System;
using System.Windows;
using ShiftMaker.Helpers;
using ShiftMaker.Models;
using ShiftMaker.Services;

namespace ShiftMaker.Views;

public enum DateConfirmAction
{
    Cancel,
    Edit,
    Next
}

public partial class DateConfirmWindow : Window
{
    public DateConfirmAction ResultAction { get; private set; } = DateConfirmAction.Cancel;

    public DateConfirmWindow(AppLanguage lang, DateTime weekStart, string saveFolderPath)
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyModernWindowChromeIfSupported(this, WindowsThemeHelper.IsCurrentAppDarkTheme());

        DateTime start = weekStart.Date;
        DateTime end = WeekDateHelper.GetWeekEnd(start);
        string startStr = $"{WeekDateHelper.FormatFullDate(start, lang)} ({WeekDateHelper.GetDayName(start, 0, lang)})";
        string endStr = $"{WeekDateHelper.FormatFullDate(end, lang)} ({WeekDateHelper.GetDayName(start, 6, lang)})";

        Title = LocalizationService.T(lang, "Tarih Onayı — SHIFT MAKER", "Date Confirmation — SHIFT MAKER");
        TxtTitle.Text = LocalizationService.T(lang, "Tarih Onayı", "Date Confirmation");
        TxtSubtitle.Text = LocalizationService.T(
            lang,
            "Vardiya programı aşağıdaki tarihler için hazırlanacaktır:",
            "The shift schedule will be prepared for the following dates:");

        TxtWeekLabel.Text = WeekDateHelper.GetWeekDisplayLabel(start, lang);
        TxtDateRange.Text = $"{startStr}  —  {endStr}";
        TxtHint.Text = LocalizationService.T(
            lang,
            "Tarihler doğruysa devam edin, değiştirmek için düzenle butonunu kullanın.",
            "Proceed if the dates are correct, or click Edit to change them.");

        TxtSavePathLabel.Text = LocalizationService.T(lang, "📁 Kaydedilecek Dosya Konumu:", "📁 Save Folder Location:");
        TxtSavePathValue.Text = saveFolderPath;

        BtnCancel.Content = LocalizationService.T(lang, "İPTAL", "CANCEL");
        BtnEdit.Content = LocalizationService.T(lang, "DÜZENLE", "EDIT");
        BtnNext.Content = LocalizationService.T(lang, "DEVAM", "NEXT");
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        ResultAction = DateConfirmAction.Cancel;
        DialogResult = false;
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        ResultAction = DateConfirmAction.Edit;
        DialogResult = false;
    }

    private void BtnNext_Click(object sender, RoutedEventArgs e)
    {
        ResultAction = DateConfirmAction.Next;
        DialogResult = true;
    }
}
