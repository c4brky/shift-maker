// created by c4brky
using System.Windows;
using System.Windows.Controls;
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
        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyModernWindowChromeIfSupported(this, WindowsThemeHelper.IsCurrentAppDarkTheme());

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
                IconBadge.SetResourceReference(Border.BackgroundProperty, "WarningBgBrush");
                IconBadge.SetResourceReference(Border.BorderBrushProperty, "WarningBorderBrush");
                break;
            case AppDialogKind.Error:
                TxtIcon.Text = "❌";
                IconBadge.SetResourceReference(Border.BackgroundProperty, "ErrorBgBrush");
                IconBadge.SetResourceReference(Border.BorderBrushProperty, "ErrorBorderBrush");
                break;
            case AppDialogKind.Question:
                TxtIcon.Text = "❓";
                IconBadge.SetResourceReference(Border.BackgroundProperty, "AccentLightBrush");
                IconBadge.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                break;
            case AppDialogKind.Update:
                TxtIcon.Text = "🚀";
                IconBadge.SetResourceReference(Border.BackgroundProperty, "SuccessBgBrush");
                IconBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                break;
            default:
                TxtIcon.Text = "ℹ️";
                IconBadge.SetResourceReference(Border.BackgroundProperty, "AccentLightBrush");
                IconBadge.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                break;
        }
    }

    public bool? SelectedOption { get; private set; }
    public string? OptionalNoteText =>
        ChkOptionalNote.IsChecked == true && !string.IsNullOrWhiteSpace(TxtOptionalNote.Text)
            ? TxtOptionalNote.Text.Trim()
            : null;

    private void EnableOptionalNote(string checkboxLabel)
    {
        ChkOptionalNote.Content = checkboxLabel;
        ChkOptionalNote.IsChecked = false;
        TxtOptionalNote.Text = string.Empty;
        TxtOptionalNote.IsEnabled = false;
        TxtOptionalNote.Opacity = 0.55;
        OptionalNotePanel.Visibility = Visibility.Visible;
    }

    private void ChkOptionalNote_Changed(object sender, RoutedEventArgs e)
    {
        bool enabled = ChkOptionalNote.IsChecked == true;
        TxtOptionalNote.IsEnabled = enabled;
        TxtOptionalNote.Opacity = enabled ? 1.0 : 0.55;
        if (enabled)
            TxtOptionalNote.Focus();
    }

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

    public static (bool? Choice, string? NoteText) ShowChoiceWithOptionalNote(
        Window owner,
        string title,
        string message,
        string primaryText,
        string secondaryText,
        string noteCheckboxLabel,
        AppDialogKind kind = AppDialogKind.Question,
        string? cancelText = null)
    {
        var dlg = new AppDialogWindow(title, message, kind, null, null, primaryText) { Owner = owner };
        dlg.EnableOptionalNote(noteCheckboxLabel);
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
        return (dlg.SelectedOption, dlg.OptionalNoteText);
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
