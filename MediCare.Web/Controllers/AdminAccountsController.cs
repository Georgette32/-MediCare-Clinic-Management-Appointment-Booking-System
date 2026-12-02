using System.Security.Claims;
using MediCare.Application.Services;
using MediCare.Infrastructure.Identity;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize(Roles = MediCareRoles.Admin)]
public sealed class AdminAccountsController(IAccountProvisioningService accounts) : Controller
{
    /// <summary>Account creation now starts from the Staff list; this keeps old links and bookmarks working.</summary>
    public IActionResult Index() => RedirectToAction("Staff", "Admin");

    [HttpGet]
    public async Task<IActionResult> Doctor(CancellationToken cancellationToken)
    {
        var model = new DoctorAccountViewModel();
        await LoadSpecializationsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Doctor(DoctorAccountViewModel model, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Forbid();
        if (!ModelState.IsValid)
        {
            await LoadSpecializationsAsync(model, cancellationToken);
            return View(model);
        }

        var result = await accounts.CreateDoctorAsync(new CreateDoctorAccountRequest(
            model.Email, model.FullName, model.SpecializationId!.Value, model.AppointmentDurationMinutes!.Value), actorId, cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result.Errors);
            await LoadSpecializationsAsync(model, cancellationToken);
            return View(model);
        }

        SetNoStore();
        return View("~/Views/Shared/AccountCreated.cshtml", new AccountCreatedViewModel
        {
            FullName = model.FullName,
            UserName = model.Email,
            Role = MediCareRoles.Doctor,
            TemporaryPassword = result.TemporaryPassword!
        });
    }

    [HttpGet]
    public IActionResult Receptionist() => View(new StaffAccountViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receptionist(StaffAccountViewModel model, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Forbid();
        if (!ModelState.IsValid)
            return View(model);

        var result = await accounts.CreateReceptionistAsync(new CreateStaffAccountRequest(model.Email, model.FullName), actorId, cancellationToken);
        if (!result.Succeeded)
        {
            AddErrors(result.Errors);
            return View(model);
        }

        SetNoStore();
        return View("~/Views/Shared/AccountCreated.cshtml", new AccountCreatedViewModel
        {
            FullName = model.FullName,
            UserName = model.Email,
            Role = MediCareRoles.Receptionist,
            TemporaryPassword = result.TemporaryPassword!
        });
    }

    private async Task LoadSpecializationsAsync(DoctorAccountViewModel model, CancellationToken cancellationToken) =>
        model.Specializations = await accounts.GetSpecializationsAsync(cancellationToken);

    private void AddErrors(IEnumerable<string> errors)
    {
        foreach (var error in errors)
            ModelState.AddModelError(string.Empty, error);
    }

    private void SetNoStore() => Response.Headers.CacheControl = "no-store, no-cache";
}
