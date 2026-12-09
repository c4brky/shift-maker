// created by c4brky
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media.Animation;
using ShiftMaker.Helpers;
using ShiftMaker.Models;
using ShiftMaker.Services;

namespace ShiftMaker.Views;

public partial class InfoWindow : Window
{
    private readonly AppLanguage _lang;
    private UpdateCheckResult? _lastResult;
    private bool _isGiftOpen;

    public UpdateCheckResult? LatestResult => _lastResult;

    public InfoWindow(AppLanguage lang, UpdateCheckResult? initialResult)
    {
        InitializeComponent();
        _lang = lang;
        _lastResult = initialResult;

        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyModernWindowChromeIfSupported(this, WindowsThemeHelper.IsCurrentAppDarkTheme());
        ApplyLanguage();
        RenderUpdateResult(_lastResult);
    }

    private void ApplyLanguage()
    {
        Title = LocalizationService.T(_lang, "BİLGİ — SHIFT MAKER", "INFO — SHIFT MAKER");
        TxtAppSubtitle.Text = LocalizationService.T(_lang, "Haftalık Shift & İzin Planlayıcı", "Weekly Shift & Leave Planner");
        TxtVersionSectionTitle.Text = LocalizationService.T(_lang, "📦 SÜRÜM KONTROLÜ", "📦 VERSION CHECK");
        TxtCurrentVerLabel.Text = LocalizationService.T(_lang, "Mevcut Sürüm", "Current Version");
        TxtLatestVerLabel.Text = LocalizationService.T(_lang, "GitHub Güncel Sürüm", "Latest GitHub Version");
        BtnCheckUpdate.Content = LocalizationService.T(_lang, "🔄 ŞİMDİ KONTROL ET", "🔄 CHECK NOW");
        BtnOpenReleases.Content = LocalizationService.T(_lang, "⬇ HEMEN GÜNCELİNİ İNDİR", "⬇ DOWNLOAD LATEST");
        TxtOfflineNote.Text = LocalizationService.T(
            _lang,
            "🔒 Uygulama tüm verileri yerel olarak saklar ve internete veri göndermez. Sürüm kontrolü yalnızca GitHub üzerinden salt okunur sürüm etiketi okur.",
            "🔒 All data is stored locally and never sent online. Version check only reads the public release tag from GitHub.");

        TxtSupportTitle.Text = LocalizationService.T(_lang, "👤 GELİŞTİRİCİ & DESTEK", "👤 DEVELOPER & SUPPORT");
        BtnGithubProfile.Content = "🐙 GITHUB";
        BtnGithubRepo.Content = LocalizationService.T(_lang, "📁 PROJE", "📁 PROJECT");
        BtnDiscord.Content = LocalizationService.T(_lang, "💬 DISCORD SUNUCUSU", "💬 DISCORD SERVER");
        TxtSocialLabel.Text = LocalizationService.T(_lang, "Sosyal Medya & Platformlar", "Social Media & Platforms");
        TxtDonateHint.Text = LocalizationService.T(
            _lang,
            "💛 Projeyi desteklemek veya katkıda bulunmak isteyenler sol alttaki Bağış Yap butonunu kullanabilir.",
            "💛 If you would like to support or contribute to the project, you can use the Donate button at the bottom left.");
        BtnDonate.Content = LocalizationService.T(_lang, "💛 BAĞIŞ YAP", "💛 DONATE");
        BtnClose.Content = LocalizationService.T(_lang, "KAPAT", "CLOSE");
    }

    private void RenderUpdateResult(UpdateCheckResult? result)
    {
        var current = UpdateCheckService.GetCurrentVersion();
        TxtCurrentVerValue.Text = $"v{current.Major}.{current.Minor}.{Math.Max(0, current.Build)}";

        if (result == null)
        {
            TxtLatestVerValue.Text = "—";
            TxtUpdateStatusBadge.Text = LocalizationService.T(_lang, "Kontrol edilmedi", "Not checked");
            BadgeUpdateStatus.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "SubtleFillBrush");
            TxtUpdateStatusBadge.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "TextSecondaryBrush");
            return;
        }

        if (!result.CheckedSuccessfully)
        {
            TxtLatestVerValue.Text = LocalizationService.T(_lang, "Çevrimdışı", "Offline");
            TxtUpdateStatusBadge.Text = LocalizationService.T(_lang, "Bağlantı yok", "Offline / Unreachable");
            BadgeUpdateStatus.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "SubtleFillBrush");
            TxtUpdateStatusBadge.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "TextSecondaryBrush");
            return;
        }

        if (result.LatestVersion == null)
        {
            TxtLatestVerValue.Text = LocalizationService.T(_lang, "Etiket yok", "No tags yet");
            TxtUpdateStatusBadge.Text = LocalizationService.T(_lang, "✓ Güncel", "✓ Up to Date");
            BadgeUpdateStatus.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "SuccessBgBrush");
            TxtUpdateStatusBadge.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "SuccessTextBrush");
            return;
        }

        TxtLatestVerValue.Text = result.LatestVersionText;

        if (result.IsUpdateAvailable)
        {
            TxtUpdateStatusBadge.Text = LocalizationService.T(_lang, "● Güncelleme Mevcut", "● Update Available");
            BadgeUpdateStatus.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "ErrorBgBrush");
            TxtUpdateStatusBadge.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "ErrorTextBrush");
        }
        else
        {
            TxtUpdateStatusBadge.Text = LocalizationService.T(_lang, "✓ Güncel", "✓ Up to Date");
            BadgeUpdateStatus.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, "SuccessBgBrush");
            TxtUpdateStatusBadge.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, "SuccessTextBrush");
        }
    }

    private async void BtnCheckUpdate_Click(object sender, RoutedEventArgs e)
    {
        BtnCheckUpdate.IsEnabled = false;
        TxtUpdateStatusBadge.Text = LocalizationService.T(_lang, "Kontrol ediliyor...", "Checking...");
        _lastResult = await UpdateCheckService.CheckLatestVersionAsync();
        RenderUpdateResult(_lastResult);
        BtnCheckUpdate.IsEnabled = true;
    }

    private void BtnOpenReleases_Click(object sender, RoutedEventArgs e) =>
        OpenUrl(UpdateCheckService.DirectDownloadUrl);

    private void BtnGithubProfile_Click(object sender, RoutedEventArgs e) =>
        OpenUrl(UpdateCheckService.ProfileUrl);

    private void BtnGithubRepo_Click(object sender, RoutedEventArgs e) =>
        OpenUrl(UpdateCheckService.RepoUrl);

    private void BtnDiscord_Click(object sender, RoutedEventArgs e) =>
        OpenUrl(UpdateCheckService.DiscordUrl);

    private void BtnDonate_Click(object sender, RoutedEventArgs e) =>
        OpenUrl("https://donate.bynogame.com/c4brky");

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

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

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch
        {
            // Ignore browser launch failures
        }
    }
}
