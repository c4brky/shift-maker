// created by c4brky
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace ShiftMaker.Models;

public enum ShiftType
{
    Morning = 0,
    Mid = 1,
    Evening = 2,
    Off = 3,
    Full = 4,
    AnnualLeave = 5,
    PaidLeave = 6,
    UnpaidLeave = 7,
    Night = 8,
    Overtime = 9
}

public static class ShiftTypeExtensions
{
    public static bool IsAnyLeave(this ShiftType st) =>
        st is ShiftType.Off or ShiftType.AnnualLeave or ShiftType.PaidLeave or ShiftType.UnpaidLeave;
}

public enum LeaveMode
{
    Random = 0,
    FixedDay = 1,
    NoLeave = 2,
    AnnualLeave = 3,
    PaidLeave = 4,
    UnpaidLeave = 5
}

public enum RandomLeaveScope
{
    FirstFiveDays = 0,
    FirstSixDays = 1,
    FullWeek = 2
}

public enum ImageExportFormat
{
    Png = 0,
    Jpg = 1
}

public enum AppThemeMode
{
    Light = 0,
    Dark = 1
}

public enum AppLanguage
{
    Tr = 0,
    En = 1
}

public class ShiftTimeRange : INotifyPropertyChanged
{
    private int _startHour;
    private int _startMinute;
    private int _endHour;
    private int _endMinute;

    public int StartHour
    {
        get => _startHour;
        set { if (_startHour != value) { _startHour = value; OnPropertyChanged(); OnPropertyChanged(nameof(Formatted)); } }
    }

    public int StartMinute
    {
        get => _startMinute;
        set { if (_startMinute != value) { _startMinute = value; OnPropertyChanged(); OnPropertyChanged(nameof(Formatted)); } }
    }

    public int EndHour
    {
        get => _endHour;
        set { if (_endHour != value) { _endHour = value; OnPropertyChanged(); OnPropertyChanged(nameof(Formatted)); } }
    }

    public int EndMinute
    {
        get => _endMinute;
        set { if (_endMinute != value) { _endMinute = value; OnPropertyChanged(); OnPropertyChanged(nameof(Formatted)); } }
    }

    [JsonIgnore]
    public string Formatted => $"{StartHour:00}:{StartMinute:00} - {EndHour:00}:{EndMinute:00}";

    public ShiftTimeRange Clone() => new()
    {
        StartHour = StartHour,
        StartMinute = StartMinute,
        EndHour = EndHour,
        EndMinute = EndMinute
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class PersonConfig : INotifyPropertyChanged
{
    private string _id = Guid.NewGuid().ToString("N");
    private string _name = string.Empty;
    private LeaveMode _leaveMode = LeaveMode.Random;
    private int _selectedDayIndex = 0; // 0..6 relative to week start date
    private DateTime? _leaveRangeStart;
    private DateTime? _leaveRangeEnd;

    public string Id
    {
        get => _id;
        set { _id = value; OnPropertyChanged(); }
    }

    public string Name
    {
        get => _name;
        set { if (_name != value) { _name = value; OnPropertyChanged(); } }
    }

    public LeaveMode LeaveMode
    {
        get => _leaveMode;
        set
        {
            if (_leaveMode != value)
            {
                _leaveMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsDaySelectorEnabled));
                OnPropertyChanged(nameof(IsSpecialLeaveMode));
            }
        }
    }

    /// <summary>
    /// Day offset (0..6) relative to the selected week start date.
    /// </summary>
    public int SelectedDayIndex
    {
        get => _selectedDayIndex;
        set
        {
            if (_selectedDayIndex != value)
            {
                _selectedDayIndex = Math.Clamp(value, 0, 6);
                OnPropertyChanged();
            }
        }
    }

    public DateTime? LeaveRangeStart
    {
        get => _leaveRangeStart;
        set
        {
            var normalized = value?.Date;
            if (_leaveRangeStart != normalized)
            {
                _leaveRangeStart = normalized;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SpecialLeaveDayCount));
            }
        }
    }

    public DateTime? LeaveRangeEnd
    {
        get => _leaveRangeEnd;
        set
        {
            var normalized = value?.Date;
            if (_leaveRangeEnd != normalized)
            {
                _leaveRangeEnd = normalized;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SpecialLeaveDayCount));
            }
        }
    }

    [JsonIgnore]
    public bool IsDaySelectorEnabled => LeaveMode == LeaveMode.FixedDay;

    [JsonIgnore]
    public bool IsSpecialLeaveMode =>
        LeaveMode is LeaveMode.AnnualLeave or LeaveMode.PaidLeave or LeaveMode.UnpaidLeave;

    [JsonIgnore]
    public int SpecialLeaveDayCount
    {
        get
        {
            if (!LeaveRangeStart.HasValue || !LeaveRangeEnd.HasValue) return 0;
            var start = LeaveRangeStart.Value.Date;
            var end = LeaveRangeEnd.Value.Date;
            if (end < start) return 0;
            return (end - start).Days + 1;
        }
    }

    public bool IsDateInSpecialLeave(DateTime date)
    {
        if (!IsSpecialLeaveMode || !LeaveRangeStart.HasValue || !LeaveRangeEnd.HasValue)
            return false;
        var d = date.Date;
        var s = LeaveRangeStart.Value.Date;
        var e = LeaveRangeEnd.Value.Date;
        return d >= s && d <= e;
    }

    public ShiftType? GetSpecialLeaveShiftType() => LeaveMode switch
    {
        LeaveMode.AnnualLeave => ShiftType.AnnualLeave,
        LeaveMode.PaidLeave => ShiftType.PaidLeave,
        LeaveMode.UnpaidLeave => ShiftType.UnpaidLeave,
        _ => null
    };

    public PersonConfig Clone() => new()
    {
        Id = Id,
        Name = Name,
        LeaveMode = LeaveMode,
        SelectedDayIndex = SelectedDayIndex,
        LeaveRangeStart = LeaveRangeStart,
        LeaveRangeEnd = LeaveRangeEnd
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class CustomizationSettings : INotifyPropertyChanged
{
    private AppThemeMode _themeMode = AppThemeMode.Dark;
    private AppLanguage _language = AppLanguage.Tr;

    private string _morningColorKey = "blue";
    private string _midColorKey = "amber";
    private string _eveningColorKey = "slate";
    private string _nightColorKey = "indigo";
    private string _fullColorKey = "rose";
    private string _overtimeColorKey = "teal";
    private string _offColorKey = "emerald";
    private string _annualLeaveColorKey = "cyan";
    private string _paidLeaveColorKey = "violet";
    private string _unpaidLeaveColorKey = "orange";

    private string _customMorningLabel = string.Empty;
    private string _customMidLabel = string.Empty;
    private string _customEveningLabel = string.Empty;
    private string _customNightLabel = string.Empty;
    private string _customFullLabel = string.Empty;
    private string _customOvertimeLabel = string.Empty;
    private string _customOffLabel = string.Empty;
    private string _customAnnualLeaveLabel = string.Empty;
    private string _customPaidLeaveLabel = string.Empty;
    private string _customUnpaidLeaveLabel = string.Empty;

    private bool _enableCustomHours = true;
    private ShiftTimeRange _morningTime = new() { StartHour = 9, StartMinute = 0, EndHour = 18, EndMinute = 0 };
    private ShiftTimeRange _midTime = new() { StartHour = 11, StartMinute = 0, EndHour = 20, EndMinute = 0 };
    private ShiftTimeRange _eveningTime = new() { StartHour = 13, StartMinute = 0, EndHour = 22, EndMinute = 0 };
    private ShiftTimeRange _nightTime = new() { StartHour = 22, StartMinute = 0, EndHour = 6, EndMinute = 0 };
    private ShiftTimeRange _fullTime = new() { StartHour = 9, StartMinute = 0, EndHour = 22, EndMinute = 0 };
    private ShiftTimeRange _overtimeTime = new() { StartHour = 9, StartMinute = 0, EndHour = 18, EndMinute = 0 };

    private bool _enableLeaveCustomization = true;
    private bool _bulkLastDayLeave = false;
    private bool _noLeaveForAll = false;
    private RandomLeaveScope _randomLeaveScope = RandomLeaveScope.FirstFiveDays;
    private bool _allowLeaveOverlap = false;

    private bool _enableFullShifts = false;
    private List<string?> _fullPersonIdByDay = new() { null, null, null, null, null, null, null };
    private List<List<string>> _fullPersonIdsByDay = CreateEmptyDayPersonLists();

    private bool _enableOvertimeShifts = false;
    private List<List<string>> _overtimePersonIdsByDay = CreateEmptyDayPersonLists();

    private bool _enableDistributionCustomization = false;
    private int _dailyMorningCount = 1;
    private int _dailyMidCount = 1;
    private int _dailyEveningCount = 1;
    private int _dailyNightCount = 0;
    private int _dailyFullCount = 0;
    private int _dailyOvertimeCount = 0;
    private ShiftType _mandatoryShiftType = ShiftType.Morning;
    private ShiftType _overflowShiftType = ShiftType.Evening;
    private bool _twoWorkerPreferEvening = true;

    private bool _enableRuleBeforeAfterLeave = true;
    private bool _enableFairEarlyDistribution = true;
    private bool _enableHistoryComparison = true;
    private bool _allowHistoryRelaxation = true;
    private bool _avoidNightToMorning = true;
    private int _maxConsecutiveMorning = 0; // 0 = unlimited
    private int _maxConsecutiveEvening = 0; // 0 = unlimited

    private bool _enableExportCustomization = true;
    private ImageExportFormat _exportFormat = ImageExportFormat.Png;
    private bool _showHoursInTable = true;
    private bool _showSummaryColumns = false;

    public AppThemeMode ThemeMode
    {
        get => _themeMode;
        set { if (_themeMode != value) { _themeMode = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsDarkTheme)); } }
    }

    public AppLanguage Language
    {
        get => _language;
        set { if (_language != value) { _language = value; OnPropertyChanged(); } }
    }

    public string MorningColorKey
    {
        get => _morningColorKey;
        set { if (_morningColorKey != value) { _morningColorKey = value; OnPropertyChanged(); } }
    }

    public string MidColorKey
    {
        get => _midColorKey;
        set { if (_midColorKey != value) { _midColorKey = value; OnPropertyChanged(); } }
    }

    public string EveningColorKey
    {
        get => _eveningColorKey;
        set { if (_eveningColorKey != value) { _eveningColorKey = value; OnPropertyChanged(); } }
    }

    public string NightColorKey
    {
        get => _nightColorKey;
        set { if (_nightColorKey != value) { _nightColorKey = value; OnPropertyChanged(); } }
    }

    public string FullColorKey
    {
        get => _fullColorKey;
        set { if (_fullColorKey != value) { _fullColorKey = value; OnPropertyChanged(); } }
    }

    public string OvertimeColorKey
    {
        get => _overtimeColorKey;
        set { if (_overtimeColorKey != value) { _overtimeColorKey = value; OnPropertyChanged(); } }
    }

    public string OffColorKey
    {
        get => _offColorKey;
        set { if (_offColorKey != value) { _offColorKey = value; OnPropertyChanged(); } }
    }

    public string AnnualLeaveColorKey
    {
        get => _annualLeaveColorKey;
        set { if (_annualLeaveColorKey != value) { _annualLeaveColorKey = value; OnPropertyChanged(); } }
    }

    public string PaidLeaveColorKey
    {
        get => _paidLeaveColorKey;
        set { if (_paidLeaveColorKey != value) { _paidLeaveColorKey = value; OnPropertyChanged(); } }
    }

    public string UnpaidLeaveColorKey
    {
        get => _unpaidLeaveColorKey;
        set { if (_unpaidLeaveColorKey != value) { _unpaidLeaveColorKey = value; OnPropertyChanged(); } }
    }

    [JsonIgnore]
    public bool IsDarkTheme
    {
        get => _themeMode == AppThemeMode.Dark;
        set => ThemeMode = value ? AppThemeMode.Dark : AppThemeMode.Light;
    }

    public bool EnableCustomHours
    {
        get => _enableCustomHours;
        set { _enableCustomHours = value; OnPropertyChanged(); }
    }

    public ShiftTimeRange MorningTime
    {
        get => _morningTime;
        set { _morningTime = value; OnPropertyChanged(); }
    }

    public ShiftTimeRange MidTime
    {
        get => _midTime;
        set { _midTime = value; OnPropertyChanged(); }
    }

    public string CustomMorningLabel
    {
        get => _customMorningLabel;
        set { string v = value ?? string.Empty; if (_customMorningLabel != v) { _customMorningLabel = v; OnPropertyChanged(); } }
    }

    public string CustomMidLabel
    {
        get => _customMidLabel;
        set { string v = value ?? string.Empty; if (_customMidLabel != v) { _customMidLabel = v; OnPropertyChanged(); } }
    }

    public string CustomEveningLabel
    {
        get => _customEveningLabel;
        set { string v = value ?? string.Empty; if (_customEveningLabel != v) { _customEveningLabel = v; OnPropertyChanged(); } }
    }

    public string CustomNightLabel
    {
        get => _customNightLabel;
        set { string v = value ?? string.Empty; if (_customNightLabel != v) { _customNightLabel = v; OnPropertyChanged(); } }
    }

    public string CustomFullLabel
    {
        get => _customFullLabel;
        set { string v = value ?? string.Empty; if (_customFullLabel != v) { _customFullLabel = v; OnPropertyChanged(); } }
    }

    public string CustomOvertimeLabel
    {
        get => _customOvertimeLabel;
        set { string v = value ?? string.Empty; if (_customOvertimeLabel != v) { _customOvertimeLabel = v; OnPropertyChanged(); } }
    }

    public string CustomOffLabel
    {
        get => _customOffLabel;
        set { string v = value ?? string.Empty; if (_customOffLabel != v) { _customOffLabel = v; OnPropertyChanged(); } }
    }

    public string CustomAnnualLeaveLabel
    {
        get => _customAnnualLeaveLabel;
        set { string v = value ?? string.Empty; if (_customAnnualLeaveLabel != v) { _customAnnualLeaveLabel = v; OnPropertyChanged(); } }
    }

    public string CustomPaidLeaveLabel
    {
        get => _customPaidLeaveLabel;
        set { string v = value ?? string.Empty; if (_customPaidLeaveLabel != v) { _customPaidLeaveLabel = v; OnPropertyChanged(); } }
    }

    public string CustomUnpaidLeaveLabel
    {
        get => _customUnpaidLeaveLabel;
        set { string v = value ?? string.Empty; if (_customUnpaidLeaveLabel != v) { _customUnpaidLeaveLabel = v; OnPropertyChanged(); } }
    }

    public ShiftTimeRange EveningTime
    {
        get => _eveningTime;
        set { _eveningTime = value; OnPropertyChanged(); }
    }

    public ShiftTimeRange NightTime
    {
        get => _nightTime;
        set { _nightTime = value; OnPropertyChanged(); }
    }

    public ShiftTimeRange FullTime
    {
        get => _fullTime;
        set { _fullTime = value; OnPropertyChanged(); }
    }

    public ShiftTimeRange OvertimeTime
    {
        get => _overtimeTime;
        set { _overtimeTime = value; OnPropertyChanged(); }
    }

    public bool EnableLeaveCustomization
    {
        get => _enableLeaveCustomization;
        set { _enableLeaveCustomization = value; OnPropertyChanged(); }
    }

    public bool BulkLastDayLeave
    {
        get => _bulkLastDayLeave;
        set
        {
            if (_bulkLastDayLeave != value)
            {
                _bulkLastDayLeave = value;
                if (value) _noLeaveForAll = false;
                OnPropertyChanged();
                OnPropertyChanged(nameof(NoLeaveForAll));
            }
        }
    }

    public bool NoLeaveForAll
    {
        get => _noLeaveForAll;
        set
        {
            if (_noLeaveForAll != value)
            {
                _noLeaveForAll = value;
                if (value) _bulkLastDayLeave = false;
                OnPropertyChanged();
                OnPropertyChanged(nameof(BulkLastDayLeave));
            }
        }
    }

    public RandomLeaveScope RandomLeaveScope
    {
        get => _randomLeaveScope;
        set { _randomLeaveScope = value; OnPropertyChanged(); }
    }

    public bool AllowLeaveOverlap
    {
        get => _allowLeaveOverlap;
        set { _allowLeaveOverlap = value; OnPropertyChanged(); }
    }

    public bool EnableFullShifts
    {
        get => _enableFullShifts;
        set { if (_enableFullShifts != value) { _enableFullShifts = value; OnPropertyChanged(); } }
    }

    public List<string?> FullPersonIdByDay
    {
        get => _fullPersonIdByDay;
        set { _fullPersonIdByDay = NormalizeFullList(value); OnPropertyChanged(); }
    }

    public List<List<string>> FullPersonIdsByDay
    {
        get => _fullPersonIdsByDay;
        set { _fullPersonIdsByDay = NormalizeMultiDayLists(value); OnPropertyChanged(); }
    }

    public bool EnableOvertimeShifts
    {
        get => _enableOvertimeShifts;
        set { if (_enableOvertimeShifts != value) { _enableOvertimeShifts = value; OnPropertyChanged(); } }
    }

    public List<List<string>> OvertimePersonIdsByDay
    {
        get => _overtimePersonIdsByDay;
        set { _overtimePersonIdsByDay = NormalizeMultiDayLists(value); OnPropertyChanged(); }
    }

    public static List<List<string>> CreateEmptyDayPersonLists() =>
        Enumerable.Range(0, 7).Select(_ => new List<string>()).ToList();

    public static List<List<string>> NormalizeMultiDayLists(List<List<string>>? source)
    {
        var result = new List<List<string>>(7);
        for (int i = 0; i < 7; i++)
        {
            if (source != null && i < source.Count && source[i] != null)
            {
                result.Add(source[i].Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToList());
            }
            else
            {
                result.Add(new List<string>());
            }
        }
        return result;
    }

    public static List<string?> NormalizeFullList(List<string?>? source)
    {
        var list = new List<string?>(7);
        for (int i = 0; i < 7; i++)
            list.Add(source != null && i < source.Count && !string.IsNullOrWhiteSpace(source[i]) ? source[i] : null);
        return list;
    }

    public bool EnableDistributionCustomization
    {
        get => _enableDistributionCustomization;
        set { _enableDistributionCustomization = value; OnPropertyChanged(); }
    }

    public int DailyMorningCount
    {
        get => _dailyMorningCount;
        set { _dailyMorningCount = Math.Clamp(value, 0, 50); OnPropertyChanged(); }
    }

    public int DailyMidCount
    {
        get => _dailyMidCount;
        set { _dailyMidCount = Math.Clamp(value, 0, 50); OnPropertyChanged(); }
    }

    public int DailyEveningCount
    {
        get => _dailyEveningCount;
        set { _dailyEveningCount = Math.Clamp(value, 0, 50); OnPropertyChanged(); }
    }

    public int DailyNightCount
    {
        get => _dailyNightCount;
        set { _dailyNightCount = Math.Clamp(value, 0, 50); OnPropertyChanged(); }
    }

    public int DailyFullCount
    {
        get => _dailyFullCount;
        set { _dailyFullCount = Math.Clamp(value, 0, 50); OnPropertyChanged(); }
    }

    public int DailyOvertimeCount
    {
        get => _dailyOvertimeCount;
        set { _dailyOvertimeCount = Math.Clamp(value, 0, 50); OnPropertyChanged(); }
    }

    public ShiftType MandatoryShiftType
    {
        get => _mandatoryShiftType;
        set { _mandatoryShiftType = value; OnPropertyChanged(); }
    }

    public ShiftType OverflowShiftType
    {
        get => _overflowShiftType;
        set { _overflowShiftType = value; OnPropertyChanged(); }
    }

    public bool TwoWorkerPreferEvening
    {
        get => _twoWorkerPreferEvening;
        set { _twoWorkerPreferEvening = value; OnPropertyChanged(); }
    }

    public bool EnableRuleBeforeAfterLeave
    {
        get => _enableRuleBeforeAfterLeave;
        set { _enableRuleBeforeAfterLeave = value; OnPropertyChanged(); }
    }

    public bool EnableFairEarlyDistribution
    {
        get => _enableFairEarlyDistribution;
        set { _enableFairEarlyDistribution = value; OnPropertyChanged(); }
    }

    public bool EnableHistoryComparison
    {
        get => _enableHistoryComparison;
        set { _enableHistoryComparison = value; OnPropertyChanged(); }
    }

    public bool AllowHistoryRelaxation
    {
        get => _allowHistoryRelaxation;
        set { _allowHistoryRelaxation = value; OnPropertyChanged(); }
    }

    public bool AvoidNightToMorning
    {
        get => _avoidNightToMorning;
        set { _avoidNightToMorning = value; OnPropertyChanged(); }
    }

    public int MaxConsecutiveMorning
    {
        get => _maxConsecutiveMorning;
        set { _maxConsecutiveMorning = Math.Clamp(value, 0, 7); OnPropertyChanged(); }
    }

    public int MaxConsecutiveEvening
    {
        get => _maxConsecutiveEvening;
        set { _maxConsecutiveEvening = Math.Clamp(value, 0, 7); OnPropertyChanged(); }
    }

    public bool EnableExportCustomization
    {
        get => _enableExportCustomization;
        set { _enableExportCustomization = value; OnPropertyChanged(); }
    }

    public ImageExportFormat ExportFormat
    {
        get => _exportFormat;
        set { _exportFormat = value; OnPropertyChanged(); }
    }

    public bool ShowHoursInTable
    {
        get => _showHoursInTable;
        set { _showHoursInTable = value; OnPropertyChanged(); }
    }

    public bool ShowSummaryColumns
    {
        get => _showSummaryColumns;
        set { _showSummaryColumns = value; OnPropertyChanged(); }
    }

    public CustomizationSettings Clone() => new()
    {
        ThemeMode = ThemeMode,
        Language = Language,
        MorningColorKey = MorningColorKey,
        MidColorKey = MidColorKey,
        EveningColorKey = EveningColorKey,
        NightColorKey = NightColorKey,
        FullColorKey = FullColorKey,
        OvertimeColorKey = OvertimeColorKey,
        OffColorKey = OffColorKey,
        AnnualLeaveColorKey = AnnualLeaveColorKey,
        PaidLeaveColorKey = PaidLeaveColorKey,
        UnpaidLeaveColorKey = UnpaidLeaveColorKey,
        CustomMorningLabel = CustomMorningLabel,
        CustomMidLabel = CustomMidLabel,
        CustomEveningLabel = CustomEveningLabel,
        CustomNightLabel = CustomNightLabel,
        CustomFullLabel = CustomFullLabel,
        CustomOvertimeLabel = CustomOvertimeLabel,
        CustomOffLabel = CustomOffLabel,
        CustomAnnualLeaveLabel = CustomAnnualLeaveLabel,
        CustomPaidLeaveLabel = CustomPaidLeaveLabel,
        CustomUnpaidLeaveLabel = CustomUnpaidLeaveLabel,
        EnableCustomHours = EnableCustomHours,
        MorningTime = MorningTime.Clone(),
        MidTime = MidTime.Clone(),
        EveningTime = EveningTime.Clone(),
        NightTime = NightTime.Clone(),
        FullTime = FullTime.Clone(),
        OvertimeTime = OvertimeTime.Clone(),
        EnableLeaveCustomization = EnableLeaveCustomization,
        BulkLastDayLeave = BulkLastDayLeave,
        NoLeaveForAll = NoLeaveForAll,
        RandomLeaveScope = RandomLeaveScope,
        AllowLeaveOverlap = AllowLeaveOverlap,
        EnableFullShifts = EnableFullShifts,
        FullPersonIdByDay = NormalizeFullList(FullPersonIdByDay),
        FullPersonIdsByDay = NormalizeMultiDayLists(FullPersonIdsByDay),
        EnableOvertimeShifts = EnableOvertimeShifts,
        OvertimePersonIdsByDay = NormalizeMultiDayLists(OvertimePersonIdsByDay),
        EnableDistributionCustomization = EnableDistributionCustomization,
        DailyMorningCount = DailyMorningCount,
        DailyMidCount = DailyMidCount,
        DailyEveningCount = DailyEveningCount,
        DailyNightCount = DailyNightCount,
        DailyFullCount = DailyFullCount,
        DailyOvertimeCount = DailyOvertimeCount,
        MandatoryShiftType = MandatoryShiftType,
        OverflowShiftType = OverflowShiftType,
        TwoWorkerPreferEvening = TwoWorkerPreferEvening,
        EnableRuleBeforeAfterLeave = EnableRuleBeforeAfterLeave,
        EnableFairEarlyDistribution = EnableFairEarlyDistribution,
        EnableHistoryComparison = EnableHistoryComparison,
        AllowHistoryRelaxation = AllowHistoryRelaxation,
        AvoidNightToMorning = AvoidNightToMorning,
        MaxConsecutiveMorning = MaxConsecutiveMorning,
        MaxConsecutiveEvening = MaxConsecutiveEvening,
        EnableExportCustomization = EnableExportCustomization,
        ExportFormat = ExportFormat,
        ShowHoursInTable = ShowHoursInTable,
        ShowSummaryColumns = ShowSummaryColumns
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class PersonWeekSchedule
{
    public string PersonName { get; set; } = string.Empty;
    public ShiftType[] Days { get; set; } = new ShiftType[7];
    public int MorningCount { get; set; }
    public int MidCount { get; set; }
    public int EarlyTotal => MorningCount + MidCount;
    public int EveningCount { get; set; }
    public int NightCount { get; set; }
    public int FullCount { get; set; }
    public int OvertimeCount { get; set; }
    public int OffCount { get; set; }
}

public class WeeklySchedule
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime WeekStartDate { get; set; }
    public DateTime WeekEndDate { get; set; }
    public string WeekDisplayLabel { get; set; } = string.Empty;
    public string FileBaseName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public ShiftTimeRange MorningTime { get; set; } = new();
    public ShiftTimeRange MidTime { get; set; } = new();
    public ShiftTimeRange EveningTime { get; set; } = new();
    public ShiftTimeRange NightTime { get; set; } = new() { StartHour = 22, StartMinute = 0, EndHour = 6, EndMinute = 0 };
    public ShiftTimeRange FullTime { get; set; } = new() { StartHour = 9, StartMinute = 0, EndHour = 22, EndMinute = 0 };
    public ShiftTimeRange OvertimeTime { get; set; } = new() { StartHour = 9, StartMinute = 0, EndHour = 18, EndMinute = 0 };
    public List<PersonWeekSchedule> Rows { get; set; } = new();
    public List<string> AppliedRules { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public string? ImageFilePath { get; set; }
    public bool ShowHoursInTable { get; set; } = true;
    public bool ShowSummaryColumns { get; set; } = false;
    public bool HasFullShifts { get; set; }
    public int ComparedHistoryWeeksCount { get; set; }
    public int SimilarityOverlapCount { get; set; }
    public AppLanguage Language { get; set; } = AppLanguage.Tr;
    public string MorningColorKey { get; set; } = "blue";
    public string MidColorKey { get; set; } = "amber";
    public string EveningColorKey { get; set; } = "slate";
    public string NightColorKey { get; set; } = "indigo";
    public string FullColorKey { get; set; } = "rose";
    public string OvertimeColorKey { get; set; } = "teal";
    public string OffColorKey { get; set; } = "emerald";
    public string AnnualLeaveColorKey { get; set; } = "cyan";
    public string PaidLeaveColorKey { get; set; } = "violet";
    public string UnpaidLeaveColorKey { get; set; } = "orange";
    public string CustomMorningLabel { get; set; } = string.Empty;
    public string CustomMidLabel { get; set; } = string.Empty;
    public string CustomEveningLabel { get; set; } = string.Empty;
    public string CustomNightLabel { get; set; } = string.Empty;
    public string CustomFullLabel { get; set; } = string.Empty;
    public string CustomOvertimeLabel { get; set; } = string.Empty;
    public string CustomOffLabel { get; set; } = string.Empty;
    public string CustomAnnualLeaveLabel { get; set; } = string.Empty;
    public string CustomPaidLeaveLabel { get; set; } = string.Empty;
    public string CustomUnpaidLeaveLabel { get; set; } = string.Empty;
}

public class AppState
{
    public string SaveFolderPath { get; set; } = string.Empty;
    public bool HasUserChosenSaveFolder { get; set; }
    public bool HasUserSelectedDate { get; set; }
    public DateTime TargetStartDate { get; set; }
    public List<PersonConfig> People { get; set; } = new();
    public CustomizationSettings Settings { get; set; } = new();
    public WeeklySchedule? CurrentSchedule { get; set; }
    public DateTime LastSavedAt { get; set; } = DateTime.Now;

    public bool HasSavedWindowBounds { get; set; }
    public double WindowLeft { get; set; }
    public double WindowTop { get; set; }
    public double WindowWidth { get; set; }
    public double WindowHeight { get; set; }
    public bool IsWindowMaximized { get; set; }
}
