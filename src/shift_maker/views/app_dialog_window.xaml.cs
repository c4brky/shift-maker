// created by c4brky
using System.Windows;
using System.Windows.Media;
using ShiftMaker.Helpers;

namespace ShiftMaker.Views;

public enum AppDialogKind
{
    Info,
    Warning,
    Error,
    Question,
    Update
}

public partial class AppDialogWindow : Window
{
    public AppDialogWindow(
        string title,
        string message,
        AppDialogKind kind = AppDialogKind.Info,
        string? subtitle = null,
        string? highlightText = null,
        string primaryButtonText = "Tamam",
        string? secondaryButtonText = null)
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyModernWindowChromeIfSupported(this, true);

        Title = $"{title} — SHIFT MAKER";
        TxtTitle.Text = title;
        TxtMessage.Text = message;

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            TxtSubtitle.Text = subtitle;
            TxtSubtitle.Visibility = Visibility.Visible;
        }

        if (!string.IsNullOrWhiteSpace(highlightText))
        {
            TxtHighlight.Text = highlightText;
            HighlightBox.Visibility = Visibility.Visible;
        }

        BtnPrimary.Content = primaryButtonText;
        if (!string.IsNullOrWhiteSpace(secondaryButtonText))
        {
            BtnSecondary.Content = secondaryButtonText;
            BtnSecondary.Visibility = Visibility.Visible;
        }

        ApplyKindVisual(kind);
    }

    private void ApplyKindVisual(AppDialogKind kind)
    {
        switch (kind)
        {
            case AppDialogKind.Warning:
                TxtIcon.Text = "⚠️";
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(46, 34, 15));
                IconBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(217, 119, 6));
                break;
            case AppDialogKind.Error:
                TxtIcon.Text = "❌";
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(50, 20, 24));
                IconBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));
                break;
            case AppDialogKind.Question:
                TxtIcon.Text = "❓";
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(23, 37, 59));
                IconBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(37, 99, 235));
                break;
            case AppDialogKind.Update:
                TxtIcon.Text = "🚀";
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(18, 43, 34));
                IconBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                break;
            default:
                TxtIcon.Text = "ℹ️";
                IconBadge.Background = new SolidColorBrush(Color.FromRgb(23, 37, 59));
                IconBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(37, 99, 235));
                break;
        }
    }

    public bool? SelectedOption { get; private set; }

    private void BtnPrimary_Click(object sender, RoutedEventArgs e)
    {
        SelectedOption = true;
        DialogResult = true;
    }

    private void BtnSecondary_Click(object sender, RoutedEventArgs e)
    {
        SelectedOption = false;
        DialogResult = false;
    }

    private void BtnAltPrimary_Click(object sender, RoutedEventArgs e)
    {
        SelectedOption = false;
        DialogResult = false;
    }

    private void BtnLeftCancel_Click(object sender, RoutedEventArgs e)
    {
        SelectedOption = null;
        DialogResult = false;
    }

    public static bool? ShowChoice(
        Window owner,
        string title,
        string message,
        string primaryText,
        string secondaryText,
        AppDialogKind kind = AppDialogKind.Question,
        string? subtitle = null,
        string? highlight = null,
        string? cancelText = null)
    {
        var dlg = new AppDialogWindow(title, message, kind, subtitle, highlight, primaryText) { Owner = owner };
        if (!string.IsNullOrWhiteSpace(cancelText))
        {
            dlg.BtnAltPrimary.Content = secondaryText;
            dlg.BtnAltPrimary.Visibility = Visibility.Visible;
            dlg.BtnLeftCancel.Content = cancelText;
            dlg.BtnLeftCancel.Visibility = Visibility.Visible;
            dlg.BtnSecondary.IsCancel = false;
        }
        else
        {
            dlg.BtnSecondary.Content = secondaryText;
            dlg.BtnSecondary.Visibility = Visibility.Visible;
        }
        dlg.ShowDialog();
        return dlg.SelectedOption;
    }

    public static void ShowInfo(Window owner, string title, string message, string okText = "Tamam", AppDialogKind kind = AppDialogKind.Info, string? highlight = null)
    {
        var dlg = new AppDialogWindow(title, message, kind, null, highlight, okText) { Owner = owner };
        dlg.ShowDialog();
    }

    public static bool ShowConfirm(
        Window owner,
        string title,
        string message,
        string primaryText,
        string secondaryText,
        AppDialogKind kind = AppDialogKind.Question,
        string? subtitle = null,
        string? highlight = null)
    {
        var dlg = new AppDialogWindow(title, message, kind, subtitle, highlight, primaryText, secondaryText) { Owner = owner };
        return dlg.ShowDialog() == true;
    }
}
