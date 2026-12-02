using System.Globalization;
using System.Xml.Linq;
using MediCare.Application.Services;
using MediCare.Domain.Enums;
using MediCare.Web.Models;
using Microsoft.Extensions.Localization;

namespace MediCare.Tests;

/// <summary>Dates, relative times, status words and weekday names follow the request culture and language.</summary>
[UseEnglishCulture]
public sealed class LocalizedDisplayHelperTests
{
    private static readonly TimeZoneInfo Utc = TimeZoneInfo.Utc;
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 14, 30, 0, TimeSpan.Zero);

    /// <summary>Marks every string it translates so a test can see which text went through it.</summary>
    private sealed class MarkingLocalizer : IStringLocalizer
    {
        public LocalizedString this[string name] => new(name, "AR:" + name);

        public LocalizedString this[string name, params object[] arguments] => new(name, "AR:" + string.Format(CultureInfo.InvariantCulture, name, arguments));

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    /// <summary>Remembers each key asked for and returns it untouched.</summary>
    private sealed class RecordingLocalizer : IStringLocalizer
    {
        public HashSet<string> Keys { get; } = new(StringComparer.Ordinal);

        public LocalizedString this[string name]
        {
            get
            {
                Keys.Add(name);
                return new LocalizedString(name, name);
            }
        }

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private static CultureInfo ArabicEgypt()
    {
        var culture = new CultureInfo("ar-EG", false);
        culture.NumberFormat = CultureInfo.InvariantCulture.NumberFormat;
        return culture;
    }

    private static T WithCulture<T>(CultureInfo culture, Func<T> action)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            return action();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Clock_culture_follows_the_request_culture()
    {
        var arabic = ArabicEgypt();
        var text = WithCulture(arabic, () => new DateTime(2026, 12, 5, 14, 30, 0).ToString(Clock.Format, Clock.Culture));

        Assert.Contains("2:30", text, StringComparison.Ordinal);
        Assert.Contains(arabic.DateTimeFormat.PMDesignator, text, StringComparison.Ordinal);
        Assert.DoesNotContain("PM", text, StringComparison.Ordinal);
        Assert.Equal("2:30 PM", WithCulture(CultureInfo.GetCultureInfo("en-US"), () => new DateTime(2026, 12, 5, 14, 30, 0).ToString(Clock.Format, Clock.Culture)));
    }

    [Fact]
    public void Clinic_time_uses_the_request_culture_for_the_am_pm_marker()
    {
        var arabic = ArabicEgypt();
        var utc = new DateTimeOffset(2026, 11, 24, 11, 19, 0, TimeSpan.Zero);

        var text = WithCulture(arabic, () => ClinicTime.Format(utc, Utc));

        Assert.StartsWith("2026-11-24 11:19", text, StringComparison.Ordinal);
        Assert.Contains(arabic.DateTimeFormat.AMDesignator, text, StringComparison.Ordinal);
        Assert.Equal("2026-11-24 11:19 AM", WithCulture(CultureInfo.GetCultureInfo("en-US"), () => ClinicTime.Format(utc, Utc)));
    }

    [Fact]
    public void Describe_in_english_keeps_the_old_wording()
    {
        WithCulture(CultureInfo.GetCultureInfo("en-US"), () =>
        {
            Assert.Equal("Just now", NotificationTime.Describe(Now.AddSeconds(-20), Now, Utc));
            Assert.Equal("12 min ago", NotificationTime.Describe(Now.AddMinutes(-12), Now, Utc));
            Assert.Equal("Today 9:05 AM", NotificationTime.Describe(new DateTimeOffset(2026, 12, 5, 9, 5, 0, TimeSpan.Zero), Now, Utc));
            Assert.Equal("Yesterday 6:00 PM", NotificationTime.Describe(new DateTimeOffset(2026, 12, 4, 18, 0, 0, TimeSpan.Zero), Now, Utc));
            Assert.Equal("21 Nov 9:30 AM", NotificationTime.Describe(new DateTimeOffset(2026, 11, 21, 9, 30, 0, TimeSpan.Zero), Now, Utc));
            Assert.Equal("3 Mar 2025", NotificationTime.Describe(new DateTimeOffset(2025, 3, 3, 9, 30, 0, TimeSpan.Zero), Now, Utc));
            return 0;
        });
    }

    [Fact]
    public void Describe_goes_through_the_localizer_in_every_branch()
    {
        var localizer = new MarkingLocalizer();
        var arabic = ArabicEgypt();

        WithCulture(arabic, () =>
        {
            Assert.Equal("AR:Just now", NotificationTime.Describe(Now.AddSeconds(-20), Now, Utc, localizer));
            Assert.Equal("AR:12 min ago", NotificationTime.Describe(Now.AddMinutes(-12), Now, Utc, localizer));

            var today = new DateTimeOffset(2026, 12, 5, 9, 5, 0, TimeSpan.Zero);
            Assert.Equal("AR:Today " + today.ToString(Clock.Format, arabic), NotificationTime.Describe(today, Now, Utc, localizer));

            var yesterday = new DateTimeOffset(2026, 12, 4, 18, 0, 0, TimeSpan.Zero);
            Assert.Equal("AR:Yesterday " + yesterday.ToString(Clock.Format, arabic), NotificationTime.Describe(yesterday, Now, Utc, localizer));

            var thisYear = new DateTimeOffset(2026, 11, 21, 9, 30, 0, TimeSpan.Zero);
            Assert.Equal(thisYear.ToString("d MMM h:mm tt", arabic), NotificationTime.Describe(thisYear, Now, Utc, localizer));

            var otherYear = new DateTimeOffset(2025, 3, 3, 9, 30, 0, TimeSpan.Zero);
            Assert.Equal(otherYear.ToString("d MMM yyyy", arabic), NotificationTime.Describe(otherYear, Now, Utc, localizer));
            return 0;
        });
    }

    [Fact]
    public void Weekday_labels_start_on_saturday_and_follow_the_culture()
    {
        Assert.Equal(["Sat", "Sun", "Mon", "Tue", "Wed", "Thu", "Fri"],
            WithCulture(CultureInfo.GetCultureInfo("en-US"), () => DoctorCalendarMonth.WeekdayLabels().ToArray()));

        var arabic = ArabicEgypt();
        var names = arabic.DateTimeFormat.AbbreviatedDayNames;
        Assert.Equal(
            [names[(int)DayOfWeek.Saturday], names[(int)DayOfWeek.Sunday], names[(int)DayOfWeek.Monday], names[(int)DayOfWeek.Tuesday],
             names[(int)DayOfWeek.Wednesday], names[(int)DayOfWeek.Thursday], names[(int)DayOfWeek.Friday]],
            WithCulture(arabic, () => DoctorCalendarMonth.WeekdayLabels().ToArray()));
    }

    [Fact]
    public void Status_labels_stay_english_without_a_localizer()
    {
        Assert.Contains(">Confirmed<", QueueUi.Badge(AppointmentStatus.Confirmed).ToString(), StringComparison.Ordinal);
        Assert.Equal("Waiting for confirmation", QueueUi.Label(AppointmentStatus.Pending));
        Assert.Equal("Moved", QueueUi.Label(AppointmentStatus.Rescheduled));
        Assert.Equal("Grace expired (not checked in)", QueueBoardText.Scheduled(ScheduledBoardState.GraceExpired));
        Assert.Equal("Approved (not yet called)", QueueBoardText.Approval(WalkInApprovalState.Approved));
        Assert.Equal("Cancelled", QueueBoardText.Walk(QueueEntryStatus.Cancelled));
    }

    [Fact]
    public void Status_labels_go_through_the_localizer_when_given()
    {
        var localizer = new MarkingLocalizer();

        Assert.Contains(">AR:Confirmed<", QueueUi.Badge(AppointmentStatus.Confirmed, localizer).ToString(), StringComparison.Ordinal);
        Assert.Contains(">AR:Called<", QueueUi.Badge(QueueEntryStatus.Called, localizer).ToString(), StringComparison.Ordinal);
        Assert.Contains(">AR:Grace expired<", QueueUi.Badge(ScheduledBoardState.GraceExpired, localizer).ToString(), StringComparison.Ordinal);
        Assert.Contains(">AR:Doctor approved<", QueueUi.Badge(WalkInApprovalState.Approved, localizer).ToString(), StringComparison.Ordinal);
        Assert.Equal("AR:Waiting for confirmation", QueueUi.Label(AppointmentStatus.Pending, localizer));
        Assert.Equal("AR:No-show", QueueBoardText.Scheduled(ScheduledBoardState.NoShow, localizer));
        Assert.Equal("AR:No request", QueueBoardText.Approval(WalkInApprovalState.None, localizer));
        Assert.Equal("AR:Cancelled", QueueBoardText.Walk(QueueEntryStatus.Cancelled, localizer));
    }

    [Fact]
    public void Every_status_label_has_an_arabic_entry()
    {
        var recorder = new RecordingLocalizer();
        foreach (var state in Enum.GetValues<ScheduledBoardState>())
        {
            QueueUi.Badge(state, recorder);
            QueueBoardText.Scheduled(state, recorder);
        }

        foreach (var state in Enum.GetValues<WalkInApprovalState>())
        {
            QueueUi.Badge(state, recorder);
            QueueBoardText.Approval(state, recorder);
        }

        foreach (var status in Enum.GetValues<QueueEntryStatus>())
        {
            QueueUi.Badge(status, recorder);
            QueueBoardText.Walk(status, recorder);
        }

        foreach (var status in Enum.GetValues<AppointmentStatus>())
        {
            QueueUi.Badge(status, recorder);
            QueueUi.Label(status, recorder);
        }

        var entries = XDocument.Load(Path.Combine(WebRoot(), "Resources", "SharedResource.ar.resx")).Root!.Elements("data")
            .Select(data => (string?)data.Attribute("name") ?? string.Empty)
            .ToHashSet(StringComparer.Ordinal);
        var missing = recorder.Keys.Where(key => !entries.Contains(key)).Order(StringComparer.Ordinal).ToList();

        Assert.True(missing.Count == 0, "Missing Arabic entries:\n" + string.Join("\n", missing));
    }

    [Fact]
    public void Notification_time_words_have_arabic_entries()
    {
        var entries = XDocument.Load(Path.Combine(WebRoot(), "Resources", "SharedResource.ar.resx")).Root!.Elements("data")
            .Select(data => (string?)data.Attribute("name") ?? string.Empty)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var key in new[] { "Just now", "{0} min ago", "Today {0}", "Yesterday {0}" })
            Assert.Contains(key, entries);
    }

    private static string WebRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MediCare.Web", "MediCare.Web.csproj")))
                return Path.Combine(directory.FullName, "MediCare.Web");
            directory = directory.Parent;
        }

        throw new InvalidOperationException("MediCare.Web was not found above the test output folder.");
    }
}
