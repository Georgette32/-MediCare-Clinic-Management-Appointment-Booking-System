using System.Net;

namespace MediCare.Tests.Integration;

/// <summary>
/// Reception can book any patient with any doctor, so a Confirmed booking must open the patient's history to that doctor
/// only from the day of the visit, never months ahead.
/// </summary>
[Collection(PageWorldCollection.Name)]
public sealed class TreatingRelationshipTests(PageWorldFixture world)
{
    [Fact]
    public async Task A_future_booking_does_not_open_the_patients_history()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var patient = await world.Data.CreatePatientAsync();
        await world.Data.CreateConfirmedAppointmentAsync(
            patient.PatientId, doctor.DoctorId, world.Data.ClinicToday.AddDays(30), new TimeOnly(10, 0), new TimeOnly(10, 20));

        var session = await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password);
        var history = await session.GetAsync($"/Doctor/Patient/{patient.PatientId}/History");

        Assert.NotEqual(HttpStatusCode.OK, history.StatusCode);
    }

    [Fact]
    public async Task A_booking_for_today_opens_the_patients_history()
    {
        var doctor = await world.Data.CreateDoctorAsync();
        var patient = await world.Data.CreatePatientAsync();
        await world.Data.CreateConfirmedAppointmentAsync(
            patient.PatientId, doctor.DoctorId, world.Data.ClinicToday, new TimeOnly(23, 0), new TimeOnly(23, 20));

        var session = await PageSession.SignInAsync(world.Factory, doctor.UserName, doctor.Password);
        var history = await session.GetAsync($"/Doctor/Patient/{patient.PatientId}/History");

        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
    }
}
