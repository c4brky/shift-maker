// created by c4brky
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ShiftMaker.Models;

namespace ShiftMaker.Services;

public class SignatureFormPdfService
{
    private const double PageMargin = 32.0;
    private const double DpiScale = 2.0;

    private static readonly SolidColorBrush BlackBrush = CreateFrozenBrush(0, 0, 0);
    private static readonly SolidColorBrush WhiteBrush = CreateFrozenBrush(255, 255, 255);
    private static readonly FontFamily DocFont = new("Segoe UI, Arial");

    private enum PageElementKind
    {
        ShiftHeader,
        ShiftRow,
        SignatureSectionTitle,
        SignatureHeader,
        SignatureRow
    }

    private sealed record PageElement(PageElementKind Kind, PersonWeekSchedule? Row = null, int RowNumber = 0);

    public string ExportSignatureFormPdf(
        WeeklySchedule schedule,
        string targetFolder,
        bool isLandscape,
        AppLanguage? uiLanguage = null,
        string? signatureNote = null)
    {
        Directory.CreateDirectory(targetFolder);

        var lang = uiLanguage ?? schedule.Language;
        string orientationTag = isLandscape
            ? LocalizationService.T(lang, "Yatay", "Landscape")
            : LocalizationService.T(lang, "Dikey", "Portrait");
        string formSuffix = LocalizationService.T(lang, "Imza Formu", "Signature Form");
        string baseName = string.IsNullOrWhiteSpace(schedule.FileBaseName)
            ? WeekDateHelper.GetSafeFileBaseName(schedule.WeekStartDate)
            : schedule.FileBaseName;

        string filePath = Path.Combine(targetFolder, $"{baseName} - {formSuffix} ({orientationTag}).pdf");

        // A4 at 96 DIPs: Portrait 794 x 1123, Landscape 1123 x 794
        double pageDipW = isLandscape ? 1123.0 : 794.0;
        double pageDipH = isLandscape ? 794.0 : 1123.0;
        double contentW = pageDipW - (PageMargin * 2);
        double nameColW = isLandscape ? 185.0 : 140.0;

        // A4 in PDF points (72 pt/inch): Portrait 595.28 x 841.89, Landscape 841.89 x 595.28
        double pagePtW = isLandscape ? 841.89 : 595.28;
        double pagePtH = isLandscape ? 595.28 : 841.89;

        double sigRowH = ComputeSignatureRowHeight(contentW, nameColW, isLandscape, signatureNote);
        var pages = PaginateElements(schedule, pageDipH, isLandscape, sigRowH);
        int totalPages = pages.Count;

        var renderedPages = new List<(byte[] CompressedGray, int PixelW, int PixelH)>(totalPages);
        for (int i = 0; i < totalPages; i++)
        {
            var visual = BuildPageVisual(
                schedule,
                lang,
                pages[i],
                i + 1,
                totalPages,
                pageDipW,
                pageDipH,
                contentW,
                nameColW,
                sigRowH,
                signatureNote);

            renderedPages.Add(RenderVisualToCompressedGrayscale(visual, pageDipW, pageDipH));
        }

        WritePdfFile(filePath, renderedPages, pagePtW, pagePtH);
        return filePath;
    }

    private static double ComputeSignatureRowHeight(
        double contentW,
        double nameColW,
        bool isLandscape,
        string? signatureNote)
    {
        double baseH = isLandscape ? 28.0 : 30.0;
        if (string.IsNullOrWhiteSpace(signatureNote))
            return baseH;

        double noteColW = Math.Max(80.0, (contentW - 1.0 - nameColW) * (6.0 / 7.0) - 10.0);
        var tb = new TextBlock
        {
            Text = signatureNote.Trim(),
            FontFamily = DocFont,
            FontSize = 9.0,
            TextWrapping = TextWrapping.Wrap,
            Width = noteColW
        };
        tb.Measure(new Size(noteColW, double.PositiveInfinity));
        return Math.Max(baseH, Math.Ceiling(tb.DesiredSize.Height) + 10.0);
    }

    private static List<List<PageElement>> PaginateElements(
        WeeklySchedule schedule,
        double pageDipH,
        bool isLandscape,
        double sigRowH)
    {
        const double firstHeaderH = 56.0;
        const double contHeaderH = 30.0;
        const double footerH = 26.0;
        const double shiftHeaderH = 34.0;
        double shiftRowH = schedule.ShowHoursInTable ? 32.0 : 26.0;
        const double sigTitleH = 28.0;
        const double sigHeaderH = 28.0;

        double bodyTopFirst = PageMargin + firstHeaderH;
        double bodyTopCont = PageMargin + contHeaderH;
        double bodyBottom = pageDipH - PageMargin - footerH;

        var pages = new List<List<PageElement>>();
        var current = new List<PageElement>();
        double remaining = bodyBottom - bodyTopFirst;

        void StartNewPage()
        {
            pages.Add(current);
            current = new List<PageElement>();
            remaining = bodyBottom - bodyTopCont;
        }

        // 1. Active Shift Table
        if (remaining < shiftHeaderH + shiftRowH)
            StartNewPage();

        current.Add(new PageElement(PageElementKind.ShiftHeader));
        remaining -= shiftHeaderH;

        for (int i = 0; i < schedule.Rows.Count; i++)
        {
            if (remaining < shiftRowH)
            {
                StartNewPage();
                current.Add(new PageElement(PageElementKind.ShiftHeader));
                remaining -= shiftHeaderH;
            }

            current.Add(new PageElement(PageElementKind.ShiftRow, schedule.Rows[i], i + 1));
            remaining -= shiftRowH;
        }

        // 2. Signature & Acceptance Table
        double sigMinStart = sigTitleH + sigHeaderH + sigRowH;
        if (remaining < sigMinStart)
            StartNewPage();

        current.Add(new PageElement(PageElementKind.SignatureSectionTitle));
        remaining -= sigTitleH;

        current.Add(new PageElement(PageElementKind.SignatureHeader));
        remaining -= sigHeaderH;

        for (int i = 0; i < schedule.Rows.Count; i++)
        {
            if (remaining < sigRowH)
            {
                StartNewPage();
                current.Add(new PageElement(PageElementKind.SignatureHeader));
                remaining -= sigHeaderH;
            }

            current.Add(new PageElement(PageElementKind.SignatureRow, schedule.Rows[i], i + 1));
            remaining -= sigRowH;
        }

        if (current.Count > 0)
            pages.Add(current);

        return pages;
    }

    private static FrameworkElement BuildPageVisual(
        WeeklySchedule schedule,
        AppLanguage lang,
        List<PageElement> elements,
        int pageNum,
        int totalPages,
        double pageDipW,
        double pageDipH,
        double contentW,
        double nameColW,
        double sigRowH,
        string? signatureNote)
    {
        var root = new Grid
        {
            Width = pageDipW,
            Height = pageDipH,
            Background = WhiteBrush
        };

        var outerPad = new Grid
        {
            Margin = new Thickness(PageMargin)
        };
        outerPad.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        outerPad.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        outerPad.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Header
        UIElement header = pageNum == 1
            ? BuildFirstPageHeader(schedule, lang)
            : BuildContinuationHeader(schedule, lang);
        Grid.SetRow(header, 0);
        outerPad.Children.Add(header);

        // Body
        var bodyStack = new StackPanel { Orientation = Orientation.Vertical };
        Grid.SetRow(bodyStack, 1);

        Grid? activeShiftGrid = null;
        Grid? activeSigGrid = null;
        double shiftRowH = schedule.ShowHoursInTable ? 32.0 : 26.0;

        foreach (var el in elements)
        {
            switch (el.Kind)
            {
                case PageElementKind.ShiftHeader:
                    activeSigGrid = null;
                    activeShiftGrid = CreateTableGrid(contentW, nameColW, isSignatureTable: false);
                    AddShiftHeaderRow(activeShiftGrid, schedule, lang);
                    bodyStack.Children.Add(WrapTableWithOuterBorder(activeShiftGrid));
                    break;

                case PageElementKind.ShiftRow:
                    if (activeShiftGrid != null && el.Row != null)
                        AddShiftPersonRow(activeShiftGrid, schedule, lang, el.Row, shiftRowH);
                    break;

                case PageElementKind.SignatureSectionTitle:
                    activeShiftGrid = null;
                    bodyStack.Children.Add(new TextBlock
                    {
                        Text = LocalizationService.T(lang, "İMZA VE KABUL ALANI", "SIGNATURE & ACCEPTANCE"),
                        FontFamily = DocFont,
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Foreground = BlackBrush,
                        Margin = new Thickness(0, 12, 0, 4)
                    });
                    break;

                case PageElementKind.SignatureHeader:
                    activeShiftGrid = null;
                    activeSigGrid = CreateTableGrid(contentW, nameColW, isSignatureTable: true);
                    AddSignatureHeaderRow(activeSigGrid, lang);
                    bodyStack.Children.Add(WrapTableWithOuterBorder(activeSigGrid));
                    break;

                case PageElementKind.SignatureRow:
                    if (activeSigGrid != null && el.Row != null)
                        AddSignaturePersonRow(activeSigGrid, el.Row, el.RowNumber, sigRowH, signatureNote);
                    break;
            }
        }

        outerPad.Children.Add(bodyStack);

        // Footer
        var footer = BuildFooter(schedule, lang, pageNum, totalPages);
        Grid.SetRow(footer, 2);
        outerPad.Children.Add(footer);

        root.Children.Add(outerPad);
        return root;
    }

    private static UIElement BuildFirstPageHeader(WeeklySchedule schedule, AppLanguage lang)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };

        string startDay = WeekDateHelper.GetDayName(schedule.WeekStartDate, 0, lang);
        string endDay = WeekDateHelper.GetDayName(schedule.WeekStartDate, 6, lang);
        string dateRange = $"{WeekDateHelper.FormatFullDate(schedule.WeekStartDate, lang)} {startDay} — {WeekDateHelper.FormatFullDate(schedule.WeekEndDate, lang)} {endDay}";
        string staffText = $"{LocalizationService.T(lang, "Personel", "Staff")}: {schedule.Rows.Count}";
        string createdStr = $"{WeekDateHelper.FormatFullDate(schedule.CreatedAt, lang)} {schedule.CreatedAt:HH:mm}";
        string savedText = $"{LocalizationService.T(lang, "Kayıt Tarihi", "Saved")}: {createdStr}";

        stack.Children.Add(new TextBlock
        {
            Text = LocalizationService.T(lang, "VARDİYA ÇİZELGESİ VE İMZA KABUL FORMU", "SHIFT SCHEDULE & SIGNATURE ACCEPTANCE FORM"),
            FontFamily = DocFont,
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            Foreground = BlackBrush
        });

        var subRow = new DockPanel { Margin = new Thickness(0, 3, 0, 6) };
        var rightSaved = new TextBlock
        {
            Text = savedText,
            FontFamily = DocFont,
            FontSize = 9.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = BlackBrush,
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(rightSaved, Dock.Right);
        subRow.Children.Add(rightSaved);

        subRow.Children.Add(new TextBlock
        {
            Text = $"{dateRange}  •  {staffText}",
            FontFamily = DocFont,
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = BlackBrush,
            VerticalAlignment = VerticalAlignment.Center
        });

        stack.Children.Add(subRow);

        stack.Children.Add(new Border
        {
            Height = 1.2,
            Background = BlackBrush
        });

        return stack;
    }

    private static UIElement BuildContinuationHeader(WeeklySchedule schedule, AppLanguage lang)
    {
        var stack = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
        string weekLabel = WeekDateHelper.GetWeekDisplayLabel(schedule.WeekStartDate, lang);
        stack.Children.Add(new TextBlock
        {
            Text = $"{weekLabel} — {LocalizationService.T(lang, "Vardiya Çizelgesi ve İmza Kabul Formu (Devam)", "Shift Schedule & Signature Acceptance Form (Cont.)")}",
            FontFamily = DocFont,
            FontSize = 9.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = BlackBrush,
            Margin = new Thickness(0, 0, 0, 4)
        });
        stack.Children.Add(new Border { Height = 1, Background = BlackBrush });
        return stack;
    }

    private static UIElement BuildFooter(WeeklySchedule schedule, AppLanguage lang, int pageNum, int totalPages)
    {
        var dock = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        var pageTxt = new TextBlock
        {
            Text = LocalizationService.T(lang, $"Sayfa {pageNum} / {totalPages}", $"Page {pageNum} / {totalPages}"),
            FontFamily = DocFont,
            FontSize = 8.8,
            FontWeight = FontWeights.SemiBold,
            Foreground = BlackBrush,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        DockPanel.SetDock(pageTxt, Dock.Right);
        dock.Children.Add(pageTxt);
        return dock;
    }

    private static Border WrapTableWithOuterBorder(Grid tableGrid) => new()
    {
        BorderBrush = BlackBrush,
        BorderThickness = new Thickness(1, 1, 0, 0),
        Background = WhiteBrush,
        Child = tableGrid
    };

    private static Grid CreateTableGrid(double contentW, double nameColW, bool isSignatureTable)
    {
        var grid = new Grid { Width = contentW - 1 }; // account for 1px outer left border
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(nameColW) });

        if (isSignatureTable)
        {
            // Middle merged text column aligns with first 6 day columns; rightmost column aligns with 7th day column
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }
        else
        {
            for (int d = 0; d < 7; d++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        return grid;
    }

    private static void AddShiftHeaderRow(Grid grid, WeeklySchedule schedule, AppLanguage lang)
    {
        int rowIdx = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(34) });

        AddCell(grid, rowIdx, 0, LocalizationService.T(lang, "AD SOYAD", "NAME"), isBold: true, fontSize: 9.2, alignLeft: true);

        for (int d = 0; d < 7; d++)
        {
            var date = schedule.WeekStartDate.Date.AddDays(d);
            string dayName = LocalizationService.GetDayName(date.DayOfWeek, lang);
            string dateStr = WeekDateHelper.FormatShortDate(date, lang);
            AddCell(grid, rowIdx, d + 1, $"{dayName}\n{dateStr}", isBold: true, fontSize: 8.8, alignLeft: false);
        }
    }

    private static void AddShiftPersonRow(
        Grid grid,
        WeeklySchedule schedule,
        AppLanguage lang,
        PersonWeekSchedule person,
        double rowHeight)
    {
        int rowIdx = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(rowHeight) });

        AddCell(grid, rowIdx, 0, person.PersonName, isBold: true, fontSize: 9.2, alignLeft: true);

        for (int d = 0; d < 7; d++)
        {
            ShiftType st = d < person.Days.Length ? person.Days[d] : ShiftType.Off;
            string cellText = FormatShiftCellText(st, schedule, lang);
            AddCell(grid, rowIdx, d + 1, cellText, isBold: false, fontSize: 8.3, alignLeft: false);
        }
    }

    private static void AddSignatureHeaderRow(Grid grid, AppLanguage lang)
    {
        int rowIdx = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(28) });

        AddCell(grid, rowIdx, 0, LocalizationService.T(lang, "AD SOYAD", "NAME"), isBold: true, fontSize: 9.2, alignLeft: true);
        AddCell(grid, rowIdx, 1, LocalizationService.T(lang, "AÇIKLAMA", "NOTES"), isBold: true, fontSize: 9.2, alignLeft: true);
        AddCell(grid, rowIdx, 2, LocalizationService.T(lang, "İMZA", "SIGNATURE"), isBold: true, fontSize: 9.2, alignLeft: false);
    }

    private static void AddSignaturePersonRow(
        Grid grid,
        PersonWeekSchedule person,
        int rowNumber,
        double rowHeight,
        string? signatureNote)
    {
        int rowIdx = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(rowHeight) });

        AddCell(grid, rowIdx, 0, person.PersonName, isBold: false, fontSize: 9.0, alignLeft: true);
        AddCell(grid, rowIdx, 1, signatureNote ?? string.Empty, isBold: false, fontSize: 9.0, alignLeft: true, wrapText: true);
        AddCell(grid, rowIdx, 2, string.Empty, isBold: false, fontSize: 9.0, alignLeft: false);
    }

    private static void AddCell(
        Grid grid,
        int row,
        int col,
        string text,
        bool isBold,
        double fontSize,
        bool alignLeft,
        bool wrapText = false)
    {
        var border = new Border
        {
            BorderBrush = BlackBrush,
            BorderThickness = new Thickness(0, 0, 1, 1),
            Background = WhiteBrush,
            Padding = new Thickness(5, 3, 5, 3)
        };

        if (!string.IsNullOrEmpty(text))
        {
            border.Child = new TextBlock
            {
                Text = text,
                FontFamily = DocFont,
                FontSize = fontSize,
                FontWeight = isBold ? FontWeights.Bold : FontWeights.Normal,
                Foreground = BlackBrush,
                TextAlignment = alignLeft ? TextAlignment.Left : TextAlignment.Center,
                HorizontalAlignment = alignLeft ? HorizontalAlignment.Left : HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = wrapText ? TextWrapping.Wrap : TextWrapping.NoWrap,
                TextTrimming = wrapText ? TextTrimming.None : TextTrimming.CharacterEllipsis
            };
        }

        Grid.SetRow(border, row);
        Grid.SetColumn(border, col);
        grid.Children.Add(border);
    }

    private static string FormatShiftCellText(ShiftType st, WeeklySchedule schedule, AppLanguage lang)
    {
        string label = LocalizationService.GetShiftLabel(st, lang, uppercase: false, null, schedule);
        if (!schedule.ShowHoursInTable || st.IsAnyLeave())
            return label;

        string? hours = st switch
        {
            ShiftType.Morning => schedule.MorningTime.Formatted,
            ShiftType.Mid => schedule.MidTime.Formatted,
            ShiftType.Evening => schedule.EveningTime.Formatted,
            ShiftType.Night => schedule.NightTime.Formatted,
            ShiftType.Full => schedule.FullTime.Formatted,
            ShiftType.Overtime => schedule.OvertimeTime.Formatted,
            _ => null
        };

        return string.IsNullOrWhiteSpace(hours) ? label : $"{label}\n{hours}";
    }

    private static (byte[] CompressedGray, int PixelW, int PixelH) RenderVisualToCompressedGrayscale(
        FrameworkElement visual,
        double dipW,
        double dipH)
    {
        visual.Measure(new Size(dipW, dipH));
        visual.Arrange(new Rect(0, 0, dipW, dipH));
        visual.UpdateLayout();

        int pixelW = (int)Math.Ceiling(dipW * DpiScale);
        int pixelH = (int)Math.Ceiling(dipH * DpiScale);

        var rtb = new RenderTargetBitmap(pixelW, pixelH, 96 * DpiScale, 96 * DpiScale, PixelFormats.Pbgra32);
        rtb.Render(visual);

        int stride = pixelW * 4;
        byte[] bgra = new byte[stride * pixelH];
        rtb.CopyPixels(bgra, stride, 0);

        byte[] gray = new byte[pixelW * pixelH];
        for (int i = 0, j = 0; i < bgra.Length; i += 4, j++)
        {
            byte b = bgra[i];
            byte g = bgra[i + 1];
            byte r = bgra[i + 2];
            gray[j] = (byte)((r * 299 + g * 587 + b * 114) / 1000);
        }

        using var ms = new MemoryStream();
        using (var zlib = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
        {
            zlib.Write(gray, 0, gray.Length);
        }

        return (ms.ToArray(), pixelW, pixelH);
    }

    private static void WritePdfFile(
        string filePath,
        List<(byte[] CompressedGray, int PixelW, int PixelH)> pages,
        double pagePtW,
        double pagePtH)
    {
        using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        var offsets = new List<long>();

        void WriteAscii(string text)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(text);
            fs.Write(bytes, 0, bytes.Length);
        }

        int BeginObject(int objId)
        {
            offsets.Add(fs.Position);
            WriteAscii($"{objId} 0 obj\n");
            return objId;
        }

        void EndObject() => WriteAscii("\nendobj\n");

        WriteAscii("%PDF-1.4\n");
        fs.Write(new byte[] { (byte)'%', 0xE2, 0xE3, 0xCF, 0xD3, (byte)'\n' });

        // Object 1: Catalog, Object 2: Pages
        BeginObject(1);
        WriteAscii("<< /Type /Catalog /Pages 2 0 R >>");
        EndObject();

        int pageCount = pages.Count;
        var pageObjIds = new List<int>(pageCount);
        for (int i = 0; i < pageCount; i++)
            pageObjIds.Add(3 + (i * 3));

        BeginObject(2);
        string kids = string.Join(" ", pageObjIds.Select(id => $"{id} 0 R"));
        WriteAscii($"<< /Type /Pages /Kids [ {kids} ] /Count {pageCount} >>");
        EndObject();

        string wStr = pagePtW.ToString("F2", CultureInfo.InvariantCulture);
        string hStr = pagePtH.ToString("F2", CultureInfo.InvariantCulture);

        for (int i = 0; i < pageCount; i++)
        {
            int pageId = 3 + (i * 3);
            int contentId = pageId + 1;
            int imageId = pageId + 2;
            var (imgBytes, pxW, pxH) = pages[i];

            BeginObject(pageId);
            WriteAscii(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {wStr} {hStr}] " +
                $"/Resources << /XObject << /Im0 {imageId} 0 R >> >> /Contents {contentId} 0 R >>");
            EndObject();

            string contentStream = $"q\n{wStr} 0 0 {hStr} 0 0 cm\n/Im0 Do\nQ\n";
            byte[] contentBytes = Encoding.ASCII.GetBytes(contentStream);
            BeginObject(contentId);
            WriteAscii($"<< /Length {contentBytes.Length} >>\nstream\n");
            fs.Write(contentBytes, 0, contentBytes.Length);
            WriteAscii("endstream");
            EndObject();

            BeginObject(imageId);
            WriteAscii(
                $"<< /Type /XObject /Subtype /Image /Width {pxW} /Height {pxH} " +
                $"/ColorSpace /DeviceGray /BitsPerComponent 8 /Filter /FlateDecode /Length {imgBytes.Length} >>\nstream\n");
            fs.Write(imgBytes, 0, imgBytes.Length);
            WriteAscii("\nendstream");
            EndObject();
        }

        long xrefOffset = fs.Position;
        int totalObjects = offsets.Count + 1;
        WriteAscii($"xref\n0 {totalObjects}\n");
        WriteAscii("0000000000 65535 f \n");
        foreach (long off in offsets)
            WriteAscii($"{off:D10} 00000 n \n");

        WriteAscii($"trailer\n<< /Size {totalObjects} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n");
    }

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
