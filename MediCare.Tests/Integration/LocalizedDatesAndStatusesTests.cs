using System.Globalization;

namespace MediCare.Tests.Integration;

/// <summary>Status words, weekday names and dates on patient pages follow the language.</summary>
[Collection(PageWorldCollection.Name)]
public sealed class LocalizedDatesAndStatusesTests(PageWorldFixture world)
{
    private static Task<HttpResponseMessage> SetArabicAsync(PageSession session, string returnUrl) =>
        session.PostFormAsync("/Language/Set", "/Account/Login", [new("language", "ar"), new("returnUrl", returnUrl)]);

    private static CultureInfo ArabicEgypt() => new("ar-EG", false);

    private async Task<PageSession> PatientWithConfirmedAppointmentAsync()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var patient = await world.Data.CreatePatientAsync();
        await world.Data.CreateConfirmedAppointmentAsync(patient.PatientId, doctor.DoctorId, world.Data.ClinicTomorrow, new TimeOnly(10, 0), new TimeOnly(10, 20));
        return await PageSession.SignInAsync(world.Factory, patient.PhoneNumber, patient.Password);
    }

    [Fact]
    public async Task The_appointment_status_is_an_arabic_word_for_an_arabic_patient()
    {
        var session = await PatientWithConfirmedAppointmentAsync();
        await SetArabicAsync(session, "/Appointments/Mine");

        var html = await session.GetOkHtmlAsync("/Appointments/Mine");

        Assert.Contains("</svg>مؤكد</span>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("</svg>Confirmed</span>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_appointment_status_stays_english_by_default()
    {
        var session = await PatientWithConfirmedAppointmentAsync();

        var html = await session.GetOkHtmlAsync("/Appointments/Mine");

        Assert.Contains("</svg>Confirmed</span>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("</svg>مؤكد</span>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_calendar_header_uses_arabic_weekday_names()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var patient = await world.Data.CreatePatientAsync();
        var session = await PageSession.SignInAsync(world.Factory, patient.PhoneNumber, patient.Password);
        await SetArabicAsync(session, $"/Doctors/Details/{doctor.DoctorId}");

        var html = await session.GetOkHtmlAsync($"/Doctors/Details/{doctor.DoctorId}");

        var names = ArabicEgypt().DateTimeFormat.AbbreviatedDayNames;
        Assert.Contains($"aria-hidden=\"true\">{names[(int)DayOfWeek.Saturday]}</span>", html, StringComparison.Ordinal);
        Assert.Contains($"aria-hidden=\"true\">{names[(int)DayOfWeek.Monday]}</span>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("mc-cal-dow\" aria-hidden=\"true\">Sat</span>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("mc-cal-dow\" aria-hidden=\"true\">Mon</span>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_calendar_header_stays_english_by_default()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var patient = await world.Data.CreatePatientAsync();
        var session = await PageSession.SignInAsync(world.Factory, patient.PhoneNumber, patient.Password);

        var html = await session.GetOkHtmlAsync($"/Doctors/Details/{doctor.DoctorId}");

        Assert.Contains("mc-cal-dow\" aria-hidden=\"true\">Sat</span>", html, StringComparison.Ordinal);
        Assert.Contains("mc-cal-dow\" aria-hidden=\"true\">Mon</span>", html, StringComparison.Ordinal);
    }
}
