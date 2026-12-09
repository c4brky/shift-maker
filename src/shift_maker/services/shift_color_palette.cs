// created by c4brky
using System;
using System.Collections.Generic;
using System.Windows.Media;
using ShiftMaker.Models;

namespace ShiftMaker.Services;

public sealed record ShiftColorPreset(
    string Key,
    string NameTr,
    string NameEn,
    Color Bg,
    Color Border,
    Color Fg);

public static class ShiftColorPalette
{
    public static readonly IReadOnlyList<ShiftColorPreset> Presets = new List<ShiftColorPreset>
    {
        // Row 1 (10)
        new("blue", "Mavi", "Blue", Color.FromRgb(20, 37, 59), Color.FromRgb(37, 99, 235), Color.FromRgb(125, 211, 252)),
        new("sky", "Gök Mavisi", "Sky", Color.FromRgb(16, 42, 61), Color.FromRgb(14, 165, 233), Color.FromRgb(125, 211, 252)),
        new("cyan", "Camgöbeği", "Cyan", Color.FromRgb(17, 45, 54), Color.FromRgb(8, 145, 178), Color.FromRgb(103, 232, 249)),
        new("teal", "Turkuaz", "Teal", Color.FromRgb(17, 44, 43), Color.FromRgb(13, 148, 136), Color.FromRgb(94, 234, 212)),
        new("emerald", "Zümrüt", "Emerald", Color.FromRgb(18, 43, 34), Color.FromRgb(16, 185, 129), Color.FromRgb(110, 231, 183)),
        new("green", "Yeşil", "Green", Color.FromRgb(20, 44, 26), Color.FromRgb(22, 163, 74), Color.FromRgb(134, 239, 172)),
        new("lime", "Fıstık Yeşili", "Lime", Color.FromRgb(30, 46, 18), Color.FromRgb(101, 163, 13), Color.FromRgb(190, 242, 100)),
        new("olive", "Zeytin", "Olive", Color.FromRgb(38, 42, 20), Color.FromRgb(132, 150, 28), Color.FromRgb(217, 230, 120)),
        new("gold", "Altın", "Gold", Color.FromRgb(48, 41, 18), Color.FromRgb(202, 138, 4), Color.FromRgb(253, 224, 71)),
        new("amber", "Kehribar", "Amber", Color.FromRgb(46, 37, 19), Color.FromRgb(146, 107, 29), Color.FromRgb(251, 191, 36)),

        // Row 2 (10)
        new("orange", "Turuncu", "Orange", Color.FromRgb(56, 32, 16), Color.FromRgb(234, 88, 12), Color.FromRgb(253, 186, 116)),
        new("coral", "Mercan", "Coral", Color.FromRgb(58, 28, 24), Color.FromRgb(249, 115, 92), Color.FromRgb(254, 202, 184)),
        new("red", "Kırmızı", "Red", Color.FromRgb(56, 22, 22), Color.FromRgb(220, 38, 38), Color.FromRgb(252, 165, 165)),
        new("crimson", "Kızıl", "Crimson", Color.FromRgb(58, 18, 28), Color.FromRgb(190, 18, 60), Color.FromRgb(253, 164, 175)),
        new("rose", "Gül", "Rose", Color.FromRgb(53, 22, 33), Color.FromRgb(225, 29, 72), Color.FromRgb(253, 164, 175)),
        new("pink", "Pembe", "Pink", Color.FromRgb(56, 22, 46), Color.FromRgb(219, 39, 119), Color.FromRgb(249, 168, 212)),
        new("fuchsia", "Fuşya", "Fuchsia", Color.FromRgb(54, 20, 56), Color.FromRgb(192, 38, 211), Color.FromRgb(240, 171, 252)),
        new("purple", "Eflatun", "Purple", Color.FromRgb(46, 24, 60), Color.FromRgb(147, 51, 234), Color.FromRgb(216, 180, 254)),
        new("violet", "Mor", "Violet", Color.FromRgb(41, 27, 62), Color.FromRgb(124, 58, 237), Color.FromRgb(196, 181, 253)),
        new("indigo", "Çivit", "Indigo", Color.FromRgb(27, 30, 62), Color.FromRgb(79, 70, 229), Color.FromRgb(165, 180, 252)),

        // Row 3 (10)
        new("navy", "Lacivert", "Navy", Color.FromRgb(18, 28, 54), Color.FromRgb(30, 64, 175), Color.FromRgb(147, 197, 253)),
        new("cobalt", "Kobalt", "Cobalt", Color.FromRgb(22, 34, 64), Color.FromRgb(59, 130, 246), Color.FromRgb(191, 219, 254)),
        new("ice", "Buz Mavisi", "Ice Blue", Color.FromRgb(24, 44, 58), Color.FromRgb(56, 189, 248), Color.FromRgb(224, 242, 254)),
        new("aqua", "Su Yeşili", "Aqua", Color.FromRgb(16, 48, 48), Color.FromRgb(45, 212, 191), Color.FromRgb(153, 246, 228)),
        new("mint", "Nane", "Mint", Color.FromRgb(20, 48, 38), Color.FromRgb(52, 211, 153), Color.FromRgb(167, 243, 208)),
        new("forest", "Orman", "Forest", Color.FromRgb(18, 38, 24), Color.FromRgb(21, 128, 61), Color.FromRgb(134, 239, 172)),
        new("moss", "Yosun", "Moss", Color.FromRgb(30, 42, 24), Color.FromRgb(77, 124, 15), Color.FromRgb(217, 249, 157)),
        new("sand", "Kum", "Sand", Color.FromRgb(48, 42, 28), Color.FromRgb(180, 145, 80), Color.FromRgb(253, 230, 138)),
        new("bronze", "Bronz", "Bronze", Color.FromRgb(48, 34, 22), Color.FromRgb(180, 83, 9), Color.FromRgb(252, 211, 77)),
        new("copper", "Bakır", "Copper", Color.FromRgb(52, 30, 22), Color.FromRgb(194, 65, 12), Color.FromRgb(253, 186, 116)),

        // Row 4 (10)
        new("salmon", "Somon", "Salmon", Color.FromRgb(56, 28, 30), Color.FromRgb(244, 63, 94), Color.FromRgb(254, 205, 211)),
        new("ruby", "Yakut", "Ruby", Color.FromRgb(54, 18, 34), Color.FromRgb(225, 29, 72), Color.FromRgb(251, 113, 133)),
        new("magenta", "Macenta", "Magenta", Color.FromRgb(56, 18, 48), Color.FromRgb(217, 70, 239), Color.FromRgb(245, 208, 254)),
        new("lavender", "Lavanta", "Lavender", Color.FromRgb(38, 30, 58), Color.FromRgb(139, 92, 246), Color.FromRgb(221, 214, 254)),
        new("plum", "Erik", "Plum", Color.FromRgb(44, 22, 48), Color.FromRgb(162, 28, 175), Color.FromRgb(232, 121, 249)),
        new("slate", "Antrasit Gri", "Slate Gray", Color.FromRgb(44, 48, 56), Color.FromRgb(82, 88, 102), Color.FromRgb(209, 213, 219)),
        new("steel", "Çelik Gri", "Steel", Color.FromRgb(34, 42, 52), Color.FromRgb(100, 116, 139), Color.FromRgb(203, 213, 225)),
        new("graphite", "Grafit", "Graphite", Color.FromRgb(36, 38, 42), Color.FromRgb(113, 113, 122), Color.FromRgb(228, 228, 231)),
        new("stone", "Taş Gri", "Stone", Color.FromRgb(44, 40, 38), Color.FromRgb(120, 113, 108), Color.FromRgb(214, 211, 209)),
        new("pearl", "İnci", "Pearl", Color.FromRgb(46, 48, 54), Color.FromRgb(148, 163, 184), Color.FromRgb(241, 245, 249))
    };

    public static string GetDefaultKey(ShiftType shiftType) => shiftType switch
    {
        ShiftType.Morning => "blue",
        ShiftType.Mid => "amber",
        ShiftType.Evening => "slate",
        ShiftType.Night => "indigo",
        ShiftType.Off => "emerald",
        ShiftType.Full => "rose",
        ShiftType.Overtime => "teal",
        ShiftType.AnnualLeave => "cyan",
        ShiftType.PaidLeave => "violet",
        ShiftType.UnpaidLeave => "orange",
        _ => "slate"
    };

    public static ShiftColorPreset GetPreset(string? key, ShiftType fallbackType)
    {
        if (!string.IsNullOrWhiteSpace(key))
        {
            foreach (var preset in Presets)
            {
                if (string.Equals(preset.Key, key, StringComparison.OrdinalIgnoreCase))
                    return preset;
            }
        }

        string defKey = GetDefaultKey(fallbackType);
        foreach (var preset in Presets)
        {
            if (string.Equals(preset.Key, defKey, StringComparison.OrdinalIgnoreCase))
                return preset;
        }

        return Presets[0];
    }

    public static (Color Bg, Color Border, Color Fg) GetThemeColors(ShiftColorPreset preset, bool isDark)
    {
        if (isDark)
            return (preset.Bg, preset.Border, preset.Fg);

        RgbToHsl(preset.Border, out double h, out double s, out double _);

        // Keep neutral grays clean; boost chromatic hues so light cells never look muddy or washed out
        bool isNeutral = s < 0.16;
        double bgS = isNeutral ? s : Math.Clamp(s, 0.72, 0.92);
        double bdS = isNeutral ? s : Math.Clamp(s, 0.68, 0.90);
        double fgS = isNeutral ? s : Math.Clamp(s, 0.70, 0.92);

        var bg = HslToRgb(h, bgS, isNeutral ? 0.87 : 0.86);
        var border = HslToRgb(h, bdS, isNeutral ? 0.48 : 0.44);
        var fg = HslToRgb(h, fgS, isNeutral ? 0.16 : 0.20);
        return (bg, border, fg);
    }

    private static void RgbToHsl(Color c, out double h, out double s, out double l)
    {
        double r = c.R / 255.0;
        double g = c.G / 255.0;
        double b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        l = (max + min) / 2.0;

        if (Math.Abs(max - min) < 1e-6)
        {
            h = 0;
            s = 0;
            return;
        }

        double d = max - min;
        s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);

        if (max == r)
            h = (g - b) / d + (g < b ? 6.0 : 0.0);
        else if (max == g)
            h = (b - r) / d + 2.0;
        else
            h = (r - g) / d + 4.0;

        h /= 6.0;
    }

    private static Color HslToRgb(double h, double s, double l)
    {
        if (s < 1e-6)
        {
            byte v = (byte)Math.Round(Math.Clamp(l, 0, 1) * 255.0);
            return Color.FromRgb(v, v, v);
        }

        static double HueToRgb(double p, double q, double t)
        {
            if (t < 0) t += 1;
            if (t > 1) t -= 1;
            if (t < 1.0 / 6.0) return p + (q - p) * 6.0 * t;
            if (t < 1.0 / 2.0) return q;
            if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6.0;
            return p;
        }

        double q = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
        double p = 2.0 * l - q;
        byte r = (byte)Math.Round(Math.Clamp(HueToRgb(p, q, h + 1.0 / 3.0), 0, 1) * 255.0);
        byte g = (byte)Math.Round(Math.Clamp(HueToRgb(p, q, h), 0, 1) * 255.0);
        byte b = (byte)Math.Round(Math.Clamp(HueToRgb(p, q, h - 1.0 / 3.0), 0, 1) * 255.0);
        return Color.FromRgb(r, g, b);
    }

    public static string GetKeyForShift(ShiftType shiftType, CustomizationSettings? settings)
    {
        if (settings == null) return GetDefaultKey(shiftType);
        return shiftType switch
        {
            ShiftType.Morning => settings.MorningColorKey,
            ShiftType.Mid => settings.MidColorKey,
            ShiftType.Evening => settings.EveningColorKey,
            ShiftType.Night => settings.NightColorKey,
            ShiftType.Off => settings.OffColorKey,
            ShiftType.Full => settings.FullColorKey,
            ShiftType.Overtime => settings.OvertimeColorKey,
            ShiftType.AnnualLeave => settings.AnnualLeaveColorKey,
            ShiftType.PaidLeave => settings.PaidLeaveColorKey,
            ShiftType.UnpaidLeave => settings.UnpaidLeaveColorKey,
            _ => GetDefaultKey(shiftType)
        };
    }

    public static string GetKeyForShift(ShiftType shiftType, WeeklySchedule? schedule)
    {
        if (schedule == null) return GetDefaultKey(shiftType);
        return shiftType switch
        {
            ShiftType.Morning => schedule.MorningColorKey,
            ShiftType.Mid => schedule.MidColorKey,
            ShiftType.Evening => schedule.EveningColorKey,
            ShiftType.Night => schedule.NightColorKey,
            ShiftType.Off => schedule.OffColorKey,
            ShiftType.Full => schedule.FullColorKey,
            ShiftType.Overtime => schedule.OvertimeColorKey,
            ShiftType.AnnualLeave => schedule.AnnualLeaveColorKey,
            ShiftType.PaidLeave => schedule.PaidLeaveColorKey,
            ShiftType.UnpaidLeave => schedule.UnpaidLeaveColorKey,
            _ => GetDefaultKey(shiftType)
        };
    }
}
