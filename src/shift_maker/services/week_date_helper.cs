// made by c4brky
using System;
using System.IO;
using System.Linq;
using ShiftMaker.Models;

namespace ShiftMaker.Services;

public static class WeekDateHelper
{
    public static readonly int[] ValidHours = Enumerable.Range(7, 16).ToArray(); // 07..22
    public static readonly int[] AllHours = Enumerable.Range(0, 24).ToArray();   // 00..23
    public static readonly int[] ValidMinutes = { 0, 15, 30, 45 };

    public static DateTime GetMonday(DateTime date)
    {
        var d = date.Date;
        int diff = (7 + (d.DayOfWeek - DayOfWeek.Monday)) % 7;
        return d.AddDays(-diff);
    }

    public static DateTime GetWeekEnd(DateTime startDate) => startDate.Date.AddDays(6);

    /// <summary>
    /// Returns Monday of the current week, or next Monday if today is Saturday (6th day) or Sunday (7th day).
    /// </summary>
    public static DateTime GetSuggestedWeekStart(DateTime? today = null)
    {
        var d = (today ?? DateTime.Today).Date;
        var monday = GetMonday(d);
        if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday)
            return monday.AddDays(7);
        return monday;
    }

    /// <summary>
    /// Formats week label e.g. "2026 - 11.23/11.29" or "2026 - 11.30/12.06".
    /// </summary>
    public static string GetWeekDisplayLabel(DateTime startDate, AppLanguage lang = AppLanguage.Tr)
    {
        var start = startDate.Date;
        var end = start.AddDays(6);

        if (lang == AppLanguage.En)
        {
            if (start.Year == end.Year)
                return $"{start:yyyy} - {start:MM}/{start:dd}–{end:MM}/{end:dd}";
            return $"{start:MM}/{start:dd}/{start:yyyy} – {end:MM}/{end:dd}/{end:yyyy}";
        }

        if (start.Year == end.Year)
            return $"{start:yyyy} - {start:dd}.{start:MM}/{end:dd}.{end:MM}";

        return $"{start:dd}.{start:MM}.{start:yyyy}/{end:dd}.{end:MM}.{end:yyyy}";
    }

    public static string FormatShortDate(DateTime date, AppLanguage lang) =>
        lang == AppLanguage.En ? $"{date:MM/dd}" : $"{date:dd.MM}";

    public static string FormatFullDate(DateTime date, AppLanguage lang) =>
        lang == AppLanguage.En ? $"{date:MM/dd/yyyy}" : $"{date:dd.MM.yyyy}";

    /// <summary>
    /// Formats a Windows-safe file base name e.g. "2026 - 11.23-11.29".
    /// </summary>
    public static string GetSafeFileBaseName(DateTime startDate)
    {
        var label = GetWeekDisplayLabel(startDate).Replace('/', '-');
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            label = label.Replace(c, '-');
        }
        return label;
    }

    public static string GetDayName(DateTime startDate, int dayOffset, AppLanguage lang = AppLanguage.Tr)
    {
        var date = startDate.Date.AddDays(dayOffset);
        return LocalizationService.GetDayName(date.DayOfWeek, lang);
    }

    public static string GetDayHeaderLabel(DateTime startDate, int dayOffset, AppLanguage lang = AppLanguage.Tr)
    {
        var date = startDate.Date.AddDays(dayOffset);
        string dayName = LocalizationService.GetDayName(date.DayOfWeek, lang);
        string dateStr = lang == AppLanguage.En ? $"{date:MM/dd}" : $"{date:dd.MM}";
        return $"{dayName}\n{dateStr}";
    }
}
