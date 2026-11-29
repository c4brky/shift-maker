// created by c4brky
using System;
using ShiftMaker.Models;

namespace ShiftMaker.Services;

public static class LocalizationService
{
    public static bool IsEnglish(AppLanguage lang) => lang == AppLanguage.En;

    public static string T(AppLanguage lang, string tr, string en) =>
        lang == AppLanguage.En ? en : tr;

    public static string GetDayName(DayOfWeek dayOfWeek, AppLanguage lang)
    {
        return (dayOfWeek, lang) switch
        {
            (DayOfWeek.Monday, AppLanguage.En) => "Monday",
            (DayOfWeek.Tuesday, AppLanguage.En) => "Tuesday",
            (DayOfWeek.Wednesday, AppLanguage.En) => "Wednesday",
            (DayOfWeek.Thursday, AppLanguage.En) => "Thursday",
            (DayOfWeek.Friday, AppLanguage.En) => "Friday",
            (DayOfWeek.Saturday, AppLanguage.En) => "Saturday",
            (DayOfWeek.Sunday, AppLanguage.En) => "Sunday",

            (DayOfWeek.Monday, _) => "Pazartesi",
            (DayOfWeek.Tuesday, _) => "Salı",
            (DayOfWeek.Wednesday, _) => "Çarşamba",
            (DayOfWeek.Thursday, _) => "Perşembe",
            (DayOfWeek.Friday, _) => "Cuma",
            (DayOfWeek.Saturday, _) => "Cumartesi",
            _ => "Pazar"
        };
    }

    public static string GetShiftLabel(
        ShiftType st,
        AppLanguage lang,
        bool uppercase = true,
        CustomizationSettings? settings = null,
        WeeklySchedule? schedule = null)
    {
        string? custom = st switch
        {
            ShiftType.Morning => schedule?.CustomMorningLabel ?? settings?.CustomMorningLabel,
            ShiftType.Mid => schedule?.CustomMidLabel ?? settings?.CustomMidLabel,
            ShiftType.Evening => schedule?.CustomEveningLabel ?? settings?.CustomEveningLabel,
            ShiftType.Night => schedule?.CustomNightLabel ?? settings?.CustomNightLabel,
            ShiftType.Full => schedule?.CustomFullLabel ?? settings?.CustomFullLabel,
            ShiftType.Overtime => schedule?.CustomOvertimeLabel ?? settings?.CustomOvertimeLabel,
            ShiftType.Off => schedule?.CustomOffLabel ?? settings?.CustomOffLabel,
            ShiftType.AnnualLeave => schedule?.CustomAnnualLeaveLabel ?? settings?.CustomAnnualLeaveLabel,
            ShiftType.PaidLeave => schedule?.CustomPaidLeaveLabel ?? settings?.CustomPaidLeaveLabel,
            ShiftType.UnpaidLeave => schedule?.CustomUnpaidLeaveLabel ?? settings?.CustomUnpaidLeaveLabel,
            _ => null
        };
        if (!string.IsNullOrWhiteSpace(custom))
        {
            string trimmed = custom.Trim();
            return uppercase ? trimmed.ToUpperInvariant() : trimmed;
        }

        return (st, lang) switch
        {
            (ShiftType.Morning, AppLanguage.En) => uppercase ? "MORNING" : "Morning",
            (ShiftType.Mid, AppLanguage.En) => uppercase ? "MID SHIFT" : "Mid Shift",
            (ShiftType.Evening, AppLanguage.En) => uppercase ? "EVENING" : "Evening",
            (ShiftType.Night, AppLanguage.En) => uppercase ? "NIGHT" : "Night",
            (ShiftType.Off, AppLanguage.En) => uppercase ? "WEEKLY OFF" : "Weekly Off",
            (ShiftType.Full, AppLanguage.En) => "FULL",
            (ShiftType.Overtime, AppLanguage.En) => uppercase ? "OVERTIME" : "Overtime",
            (ShiftType.AnnualLeave, AppLanguage.En) => uppercase ? "ANNUAL LEAVE" : "Annual Leave",
            (ShiftType.PaidLeave, AppLanguage.En) => uppercase ? "PAID LEAVE" : "Paid Leave",
            (ShiftType.UnpaidLeave, AppLanguage.En) => uppercase ? "UNPAID LEAVE" : "Unpaid Leave",

            (ShiftType.Morning, _) => uppercase ? "SABAHÇI" : "Sabahçı",
            (ShiftType.Mid, _) => uppercase ? "ARA SHIFT" : "Ara Shift",
            (ShiftType.Evening, _) => uppercase ? "AKŞAMCI" : "Akşamcı",
            (ShiftType.Night, _) => uppercase ? "GECECİ" : "Gececi",
            (ShiftType.Off, _) => uppercase ? "HAFTALIK İZİN" : "Haftalık İzin",
            (ShiftType.Full, _) => uppercase ? "FULL" : "Full",
            (ShiftType.Overtime, _) => uppercase ? "MESAİ" : "Mesai",
            (ShiftType.AnnualLeave, _) => uppercase ? "SENELİK İZİN" : "Senelik İzin",
            (ShiftType.PaidLeave, _) => uppercase ? "ÜCRETLİ İZİN" : "Ücretli İzin",
            (ShiftType.UnpaidLeave, _) => uppercase ? "ÜCRETSİZ İZİN" : "Ücretsiz İzin",
            _ => "-"
        };
    }

    public static (string line1, string line2) GetLeaveTwoLines(
        ShiftType st,
        AppLanguage lang,
        CustomizationSettings? settings = null,
        WeeklySchedule? schedule = null)
    {
        string? custom = st switch
        {
            ShiftType.Off => schedule?.CustomOffLabel ?? settings?.CustomOffLabel,
            ShiftType.AnnualLeave => schedule?.CustomAnnualLeaveLabel ?? settings?.CustomAnnualLeaveLabel,
            ShiftType.PaidLeave => schedule?.CustomPaidLeaveLabel ?? settings?.CustomPaidLeaveLabel,
            ShiftType.UnpaidLeave => schedule?.CustomUnpaidLeaveLabel ?? settings?.CustomUnpaidLeaveLabel,
            _ => null
        };

        if (!string.IsNullOrWhiteSpace(custom))
        {
            var parts = custom.Trim().ToUpperInvariant().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 2 ? (parts[0], parts[1]) : (parts[0], string.Empty);
        }

        return (st, lang) switch
        {
            (ShiftType.Off, AppLanguage.En) => ("WEEKLY", "OFF"),
            (ShiftType.AnnualLeave, AppLanguage.En) => ("ANNUAL", "LEAVE"),
            (ShiftType.PaidLeave, AppLanguage.En) => ("PAID", "LEAVE"),
            (ShiftType.UnpaidLeave, AppLanguage.En) => ("UNPAID", "LEAVE"),

            (ShiftType.Off, _) => ("HAFTALIK", "İZİN"),
            (ShiftType.AnnualLeave, _) => ("SENELİK", "İZİN"),
            (ShiftType.PaidLeave, _) => ("ÜCRETLİ", "İZİN"),
            (ShiftType.UnpaidLeave, _) => ("ÜCRETSİZ", "İZİN"),
            _ => (GetShiftLabel(st, lang, true), string.Empty)
        };
    }

    public static string GetLeaveSubLabel(AppLanguage lang) =>
        lang == AppLanguage.En ? "Rest Day" : "Dinlenme";
}
