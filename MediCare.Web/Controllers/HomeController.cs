using System.Diagnostics;
using System.Security.Claims;
using MediCare.Application.Abstractions;
using MediCare.Application.Services;
using MediCare.Domain.Enums;
using MediCare.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MediCare.Web.Models;

namespace MediCare.Web.Controllers;

public class HomeController : Controller
{
    /// <summary>Home leads with the one thing each role came to check. Every read goes through the same service its own page uses.</summary>
    public async Task<IActionResult> Index(
        [FromServices] AppointmentService appointments,
        [FromServices] IAppointmentQueryService queries,
        [FromServices] IQueueBoardService queueBoards,
        [FromServices] IClinicClock clock,
        [FromServices] IStringLocalizer<SharedResource> localizer,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return View();

        if (User.IsInRole(MediCareRoles.Patient))
        {
            if (await queries.GetPatientIdForUserAsync(userId, cancellationToken) is Guid patientId)
            {
                var board = await queries.GetPatientBoardAsync(patientId, cancellationToken);
                var next = board.Upcoming.FirstOrDefault(row => row.Record.Status is AppointmentStatus.Confirmed or AppointmentStatus.Pending)?.Record;
                if (next is null)
                {
                    ViewBag.Now = localizer["You have no upcoming visits."].Value;
                }
                else
                {
                    var day = next.Date.ToString("dddd d MMMM", Clock.Culture);
                    var time = next.StartTime.ToString(Clock.Format, Clock.Culture);
                    ViewBag.Now = next.Status == AppointmentStatus.Pending
                        ? localizer["Next visit: {0} at {1} with {2}, waiting for confirmation.", day, time, next.DoctorName].Value
                        : localizer["Next visit: {0} at {1} with {2}.", day, time, next.DoctorName].Value;
                }
            }
        }
        else if (User.IsInRole(MediCareRoles.Doctor))
        {
            try
            {
                var board = await queueBoards.GetOwnDoctorQueueBoardAsync(userId, clock.Today, cancellationToken);
                var waiting = board.Scheduled.Count(item => item.State == ScheduledBoardState.Waiting)
                    + board.WalkIns.Count(item => item.Status == QueueEntryStatus.Waiting);
                var toArrive = board.Scheduled.Count(item => item.State == ScheduledBoardState.NotArrived);
                ViewBag.Now = localizer["{0} waiting now, {1} still to arrive today.", waiting, toArrive].Value;
            }
            catch (UnauthorizedAccessException)
            {
                // An account without an active doctor profile still gets the plain Home page.
            }
        }
        else if (User.IsInRole(MediCareRoles.Receptionist) || User.IsInRole(MediCareRoles.Admin))
        {
            var pending = (await appointments.GetPendingAsync(cancellationToken)).Count;
            ViewBag.PendingRequests = pending;
            ViewBag.Now = pending == 0
                ? localizer["No appointment requests are waiting."].Value
                : pending == 1
                    ? localizer["{0} appointment request is waiting for an answer.", pending].Value
                    : localizer["{0} appointment requests are waiting for an answer.", pending].Value;
        }

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
