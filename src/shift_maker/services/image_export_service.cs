// created by c4brky
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ShiftMaker.Models;

namespace ShiftMaker.Services;

public class ImageExportService
{
    public string ExportScheduleImage(
        WeeklySchedule schedule,
        string targetFolder,
        ImageExportFormat format,
        AppThemeMode themeMode = AppThemeMode.Dark)
    {
        Directory.CreateDirectory(targetFolder);

        string extension = format == ImageExportFormat.Jpg ? ".jpg" : ".png";
        string filePath = Path.Combine(targetFolder, $"{schedule.FileBaseName}{extension}");

        var visual = BuildExportVisual(schedule, themeMode);

        const double width = 1420;
        visual.Width = width;
        visual.Measure(new Size(width, double.PositiveInfinity));
        double height = Math.Ceiling(visual.DesiredSize.Height);
        visual.Arrange(new Rect(0, 0, width, height));
        visual.UpdateLayout();

        const double dpiScale = 2.0;
        int pixelWidth = (int)Math.Ceiling(width * dpiScale);
        int pixelHeight = (int)Math.Ceiling(height * dpiScale);

        var rtb = new RenderTargetBitmap(pixelWidth, pixelHeight, 96 * dpiScale, 96 * dpiScale, PixelFormats.Pbgra32);
        rtb.Render(visual);

        BitmapEncoder encoder = format == ImageExportFormat.Jpg
            ? new JpegBitmapEncoder { QualityLevel = 95 }
            : new PngBitmapEncoder();

        encoder.Frames.Add(BitmapFrame.Create(rtb));

        using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        encoder.Save(stream);

        return filePath;
    }

    private static Border BuildExportVisual(WeeklySchedule schedule, AppThemeMode themeMode)
    {
        bool dark = themeMode == AppThemeMode.Dark;
        var lang = schedule.Language;

        var bgBrush = new SolidColorBrush(dark ? Color.FromRgb(20, 21, 24) : Color.FromRgb(213, 220, 230));
        var cardBrush = new SolidColorBrush(dark ? Color.FromRgb(28, 30, 34) : Color.FromRgb(247, 249, 252));
        var borderBrush = new SolidColorBrush(dark ? Color.FromRgb(47, 51, 59) : Color.FromRgb(176, 188, 207));
        var headerCellBg = dark ? Color.FromRgb(36, 39, 44) : Color.FromRgb(216, 223, 234);
        var rowEvenBg = dark ? Color.FromRgb(28, 30, 34) : Color.FromRgb(247, 249, 252);
        var rowOddBg = dark ? Color.FromRgb(33, 36, 41) : Color.FromRgb(233, 238, 246);
        var cellLineColor = Colors.Black;

        var textDark = new SolidColorBrush(dark ? Color.FromRgb(241, 243, 245) : Color.FromRgb(15, 23, 42));
        var textMuted = new SolidColorBrush(dark ? Color.FromRgb(160, 168, 180) : Color.FromRgb(71, 85, 105));
        var accentBrush = new SolidColorBrush(dark ? Color.FromRgb(96, 165, 250) : Color.FromRgb(29, 78, 216));

        bool showFull = schedule.HasFullShifts || schedule.Rows.Any(r => r.FullCount > 0 || r.Days.Any(d => d == ShiftType.Full));
        bool showNight = schedule.Rows.Any(r => r.Days.Any(d => d == ShiftType.Night));
        bool showOvertime = schedule.Rows.Any(r => r.Days.Any(d => d == ShiftType.Overtime));
        bool showAnnual = schedule.Rows.Any(r => r.Days.Any(d => d == ShiftType.AnnualLeave));
        bool showPaid = schedule.Rows.Any(r => r.Days.Any(d => d == ShiftType.PaidLeave));
        bool showUnpaid = schedule.Rows.Any(r => r.Days.Any(d => d == ShiftType.UnpaidLeave));

        var root = new Border
        {
            Background = cardBrush,
            Padding = new Thickness(0)
        };

        var stack = new StackPanel();

        var headerGrid = new Grid { Margin = new Thickness(24, 20, 24, 18) };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var culture = lang == AppLanguage.Tr ? new CultureInfo("tr-TR") : CultureInfo.InvariantCulture;
        string startDayName = WeekDateHelper.GetDayName(schedule.WeekStartDate, 0, lang);
        string endDayName = WeekDateHelper.GetDayName(schedule.WeekStartDate, 6, lang);
        string staffWord = LocalizationService.T(lang, "PERSONEL", "STAFF");
        string savedWord = LocalizationService.T(lang, "KAYDEDİLDİ", "SAVED");
        string createdDateStr = $"{WeekDateHelper.FormatFullDate(schedule.CreatedAt, lang)} {schedule.CreatedAt:HH:mm}";

        var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titleStack.Children.Add(new TextBlock
        {
            Text = $"{WeekDateHelper.FormatFullDate(schedule.WeekStartDate, lang)} {startDayName}  —  {WeekDateHelper.FormatFullDate(schedule.WeekEndDate, lang)} {endDayName}",
            FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
            FontSize = 22,
            FontWeight = FontWeights.Bold,
            Foreground = textDark
        });

        var metaRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 0)
        };
        var brandPill = CreateBrandMetaPill(textDark, dark);
        brandPill.Margin = new Thickness(0, 0, 8, 0);
        metaRow.Children.Add(brandPill);

        var staffPill = CreateHeaderMetaPill($"👥  {schedule.Rows.Count} {staffWord}", textDark, dark);
        staffPill.Margin = new Thickness(0, 0, 8, 0);
        metaRow.Children.Add(staffPill);

        metaRow.Children.Add(CreateHeaderMetaPill($"💾  {savedWord}: {createdDateStr}", textDark, dark));

        titleStack.Children.Add(metaRow);
        Grid.SetColumn(titleStack, 0);
        headerGrid.Children.Add(titleStack);

        var legendPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };
        legendPanel.Children.Add(CreateLegendPill(LocalizationService.GetShiftLabel(ShiftType.Morning, lang, true, null, schedule).ToUpper(culture), schedule.MorningTime.Formatted, ShiftType.Morning, schedule, dark));
        legendPanel.Children.Add(CreateLegendPill(LocalizationService.GetShiftLabel(ShiftType.Mid, lang, true, null, schedule).ToUpper(culture), schedule.MidTime.Formatted, ShiftType.Mid, schedule, dark));
        legendPanel.Children.Add(CreateLegendPill(LocalizationService.GetShiftLabel(ShiftType.Evening, lang, true, null, schedule).ToUpper(culture), schedule.EveningTime.Formatted, ShiftType.Evening, schedule, dark));
        if (showNight)
            legendPanel.Children.Add(CreateLegendPill(LocalizationService.GetShiftLabel(ShiftType.Night, lang, true, null, schedule).ToUpper(culture), schedule.NightTime.Formatted, ShiftType.Night, schedule, dark));
        if (showFull)
            legendPanel.Children.Add(CreateLegendPill(LocalizationService.GetShiftLabel(ShiftType.Full, lang, true, null, schedule).ToUpper(culture), schedule.FullTime.Formatted, ShiftType.Full, schedule, dark));
        if (showOvertime)
            legendPanel.Children.Add(CreateLegendPill(LocalizationService.GetShiftLabel(ShiftType.Overtime, lang, true, null, schedule).ToUpper(culture), schedule.OvertimeTime.Formatted, ShiftType.Overtime, schedule, dark));
        foreach (var (leaveType, include) in new[]
        {
            (ShiftType.Off, true),
            (ShiftType.AnnualLeave, showAnnual),
            (ShiftType.PaidLeave, showPaid),
            (ShiftType.UnpaidLeave, showUnpaid)
        })
        {
            if (!include) continue;
            var (l1, l2) = LocalizationService.GetLeaveTwoLines(leaveType, lang, null, schedule);
            legendPanel.Children.Add(CreateLegendPill(l1.ToUpper(culture), l2.ToUpper(culture), leaveType, schedule, dark));
        }

        Grid.SetColumn(legendPanel, 1);
        headerGrid.Children.Add(legendPanel);

        stack.Children.Add(headerGrid);

        var tableBorder = new Border
        {
            BorderBrush = borderBrush,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            ClipToBounds = true
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
        for (int d = 0; d < 7; d++)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        if (schedule.ShowSummaryColumns)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            if (showFull)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
        }

        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int r = 0; r < schedule.Rows.Count; r++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        AddCell(grid, 0, 0, LocalizationService.T(lang, "PERSONEL", "STAFF"), headerCellBg, cellLineColor, textDark, true, false);
        for (int d = 0; d < 7; d++)
        {
            string dayHeader = WeekDateHelper.GetDayHeaderLabel(schedule.WeekStartDate, d, lang);
            AddCell(grid, 0, d + 1, dayHeader, headerCellBg, cellLineColor, textDark, true, true);
        }
        if (schedule.ShowSummaryColumns)
        {
            var fullPreset = ShiftColorPalette.GetPreset(schedule.FullColorKey, ShiftType.Full);
            var fullFg = ShiftColorPalette.GetThemeColors(fullPreset, dark).Fg;
            AddCell(grid, 0, 8, LocalizationService.T(lang, "Sabah + Ara\n(Erken)", "Morning + Mid\n(Early)"), headerCellBg, cellLineColor, accentBrush, true, true);
            AddCell(grid, 0, 9, LocalizationService.GetShiftLabel(ShiftType.Evening, lang, false), headerCellBg, cellLineColor, textDark, true, true);
            if (showFull)
                AddCell(grid, 0, 10, "Full", headerCellBg, cellLineColor, new SolidColorBrush(fullFg), true, true);
        }

        for (int r = 0; r < schedule.Rows.Count; r++)
        {
            var row = schedule.Rows[r];
            var rowBg = r % 2 == 0 ? rowEvenBg : rowOddBg;

            AddCell(grid, r + 1, 0, row.PersonName, rowBg, cellLineColor, textDark, true, false);

            for (int d = 0; d < 7; d++)
            {
                var st = row.Days[d];
                var (label, sub, pillBg, pillBorder, pillFg) = GetShiftColors(st, schedule, dark);
                if (st.IsAnyLeave() && !schedule.ShowHoursInTable)
                {
                    label = LocalizationService.GetShiftLabel(st, lang, true);
                    sub = string.Empty;
                }
                AddShiftBadgeCell(grid, r + 1, d + 1, label, schedule.ShowHoursInTable ? sub : null,
                    rowBg, cellLineColor, pillBg, pillBorder, pillFg);
            }

            if (schedule.ShowSummaryColumns)
            {
                var fullPreset = ShiftColorPalette.GetPreset(schedule.FullColorKey, ShiftType.Full);
                var fullFg = ShiftColorPalette.GetThemeColors(fullPreset, dark).Fg;
                string mAbbr = lang == AppLanguage.En ? "M" : "S";
                string midAbbr = lang == AppLanguage.En ? "Mid" : "A";
                AddCell(grid, r + 1, 8, $"{row.EarlyTotal} ({row.MorningCount}{mAbbr}+{row.MidCount}{midAbbr})", rowBg, cellLineColor, accentBrush, true, true);
                AddCell(grid, r + 1, 9, $"{row.EveningCount}", rowBg, cellLineColor, textDark, false, true);
                if (showFull)
                    AddCell(grid, r + 1, 10, $"{row.FullCount}", rowBg, cellLineColor,
                        new SolidColorBrush(fullFg), row.FullCount > 0, true);
            }
        }

        tableBorder.Child = grid;
        stack.Children.Add(tableBorder);

        root.Child = stack;
        return root;
    }

    private static Border CreateHeaderMetaPill(string text, Brush fgBrush, bool dark)
    {
        return new Border
        {
            Background = new SolidColorBrush(dark ? Color.FromRgb(35, 39, 47) : Color.FromRgb(228, 233, 242)),
            BorderBrush = new SolidColorBrush(dark ? Color.FromRgb(55, 61, 73) : Color.FromRgb(176, 188, 207)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(9, 4, 9, 4),
            Child = new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = fgBrush,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    private static TextBlock CreateHeaderDotSeparator(Brush fgBrush) => new()
    {
        Text = "•",
        FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
        FontSize = 12,
        Foreground = fgBrush,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(7, 0, 7, 0)
    };

    private static Border CreateBrandMetaPill(Brush fgBrush, bool dark)
    {
        var sp = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        try
        {
            var iconBmp = new BitmapImage(new Uri("pack://application:,,,/assets/app.ico", UriKind.Absolute));
            sp.Children.Add(new System.Windows.Shapes.Rectangle
            {
                Width = 15,
                Height = 15,
                RadiusX = 4,
                RadiusY = 4,
                Fill = new ImageBrush(iconBmp) { Stretch = Stretch.UniformToFill },
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });
        }
        catch
        {
            // Ignore icon load failures in headless environments
        }

        sp.Children.Add(new TextBlock
        {
            Text = "SHIFT MAKER",
            FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = fgBrush,
            VerticalAlignment = VerticalAlignment.Center
        });

        return new Border
        {
            Background = new SolidColorBrush(dark ? Color.FromRgb(35, 39, 47) : Color.FromRgb(228, 233, 242)),
            BorderBrush = new SolidColorBrush(dark ? Color.FromRgb(55, 61, 73) : Color.FromRgb(176, 188, 207)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(9, 4, 9, 4),
            Child = sp
        };
    }

    public static (string label, string sub, Color bg, Color border, Color fg) GetShiftColors(
        ShiftType st,
        WeeklySchedule? schedule,
        bool dark,
        CustomizationSettings? settings = null)
    {
        var lang = schedule?.Language ?? settings?.Language ?? AppLanguage.Tr;
        string morningSub = schedule?.MorningTime.Formatted ?? settings?.MorningTime.Formatted ?? "";
        string midSub = schedule?.MidTime.Formatted ?? settings?.MidTime.Formatted ?? "";
        string eveningSub = schedule?.EveningTime.Formatted ?? settings?.EveningTime.Formatted ?? "";
        string nightSub = schedule?.NightTime.Formatted ?? settings?.NightTime.Formatted ?? "";
        string fullSub = schedule?.FullTime.Formatted ?? settings?.FullTime.Formatted ?? "";
        string overtimeSub = schedule?.OvertimeTime.Formatted ?? settings?.OvertimeTime.Formatted ?? "";

        string colorKey = schedule != null
            ? ShiftColorPalette.GetKeyForShift(st, schedule)
            : ShiftColorPalette.GetKeyForShift(st, settings);

        var culture = lang == AppLanguage.Tr ? new CultureInfo("tr-TR") : CultureInfo.InvariantCulture;
        var preset = ShiftColorPalette.GetPreset(colorKey, st);
        var (bg, border, fg) = ShiftColorPalette.GetThemeColors(preset, dark);
        if (st.IsAnyLeave())
        {
            var (l1, l2) = LocalizationService.GetLeaveTwoLines(st, lang, settings, schedule);
            return (l1.ToUpper(culture), l2.ToUpper(culture), bg, border, fg);
        }

        string label = LocalizationService.GetShiftLabel(st, lang, true, settings, schedule).ToUpper(culture);
        string sub = st switch
        {
            ShiftType.Morning => morningSub,
            ShiftType.Mid => midSub,
            ShiftType.Evening => eveningSub,
            ShiftType.Night => nightSub,
            ShiftType.Full => fullSub,
            ShiftType.Overtime => overtimeSub,
            _ => ""
        };

        return (label, sub, bg, border, fg);
    }

    private static Border CreateLegendPill(string title, string sub, ShiftType st, WeeklySchedule schedule, bool dark)
    {
        var (_, _, bg, border, fg) = GetShiftColors(st, schedule, dark);
        var b = new Border
        {
            Background = new SolidColorBrush(bg),
            BorderBrush = new SolidColorBrush(border),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(6, 0, 0, 0)
        };
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(fg),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        if (!string.IsNullOrWhiteSpace(sub))
        {
            sp.Children.Add(new TextBlock
            {
                Text = sub,
                FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
                FontSize = 10,
                Foreground = new SolidColorBrush(fg),
                HorizontalAlignment = HorizontalAlignment.Center
            });
        }
        b.Child = sp;
        return b;
    }

    private static Thickness GetInnerGridBorderThickness(Grid grid, int row, int col)
    {
        bool isLastCol = col >= grid.ColumnDefinitions.Count - 1;
        bool isLastRow = row >= grid.RowDefinitions.Count - 1;
        return new Thickness(0, 0, isLastCol ? 0 : 1, isLastRow ? 0 : 1);
    }

    private static void AddCell(
        Grid grid, int row, int col, string text,
        Color bgColor, Color lineColor, Brush fgBrush, bool bold, bool centered)
    {
        var border = new Border
        {
            Background = new SolidColorBrush(bgColor),
            BorderBrush = new SolidColorBrush(lineColor),
            BorderThickness = GetInnerGridBorderThickness(grid, row, col),
            Padding = new Thickness(10, 10, 10, 10)
        };

        var tb = new TextBlock
        {
            Text = text,
            FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
            FontSize = 12.5,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            Foreground = fgBrush,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            TextAlignment = centered ? TextAlignment.Center : TextAlignment.Left
        };

        border.Child = tb;
        Grid.SetRow(border, row);
        Grid.SetColumn(border, col);
        grid.Children.Add(border);
    }

    private static void AddShiftBadgeCell(
        Grid grid, int row, int col, string label, string? sub,
        Color rowBg, Color lineColor, Color pillBg, Color pillBorder, Color pillFg)
    {
        var cellBorder = new Border
        {
            Background = new SolidColorBrush(rowBg),
            BorderBrush = new SolidColorBrush(lineColor),
            BorderThickness = GetInnerGridBorderThickness(grid, row, col),
            Padding = new Thickness(0)
        };

        var pill = new Border
        {
            Background = new SolidColorBrush(pillBg),
            BorderBrush = new SolidColorBrush(pillBorder),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(0),
            Padding = new Thickness(6, 7, 6, 7),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new TextBlock
        {
            Text = label,
            FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
            FontSize = 11.5,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(pillFg),
            HorizontalAlignment = HorizontalAlignment.Center
        });

        if (!string.IsNullOrEmpty(sub))
        {
            sp.Children.Add(new TextBlock
            {
                Text = sub,
                FontFamily = new FontFamily("Segoe UI Variable, Segoe UI"),
                FontSize = 10,
                Foreground = new SolidColorBrush(pillFg),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0),
                Opacity = 0.92
            });
        }

        pill.Child = sp;
        cellBorder.Child = pill;
        Grid.SetRow(cellBorder, row);
        Grid.SetColumn(cellBorder, col);
        grid.Children.Add(cellBorder);
    }
}
