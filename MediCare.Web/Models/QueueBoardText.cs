using MediCare.Application.Services;
using MediCare.Domain.Enums;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Models;

/// <summary>
/// Display labels for queue states. Kept out of the Razor views so the wording is defined once. The English text is also
/// the resource key: pass a localizer to get the label in the current language.
/// </summary>
public static class QueueBoardText
{
    public static string Scheduled(ScheduledBoardState state, IStringLocalizer? localizer = null) => Show(localizer, state switch
    {
        ScheduledBoardState.NotArrived => "Not arrived",
        ScheduledBoardState.GraceRunning => "Grace running",
        ScheduledBoardState.GraceExpired => "Grace expired (not checked in)",
        ScheduledBoardState.Waiting => "Waiting",
        ScheduledBoardState.Called => "Called",
        ScheduledBoardState.InConsultation => "In consultation",
        ScheduledBoardState.Completed => "Completed",
        ScheduledBoardState.NoShow => "No-show",
        _ => state.ToString()
    });

    public static string Approval(WalkInApprovalState state, IStringLocalizer? localizer = null) => Show(localizer, state switch
    {
        WalkInApprovalState.None => "No request",
        WalkInApprovalState.Pending => "Pending doctor decision",
        WalkInApprovalState.Approved => "Approved (not yet called)",
        WalkInApprovalState.Used => "Used (new approval needed)",
        WalkInApprovalState.Rejected => "Rejected",
        WalkInApprovalState.Expired => "Expired",
        _ => state.ToString()
    });

    public static string Walk(QueueEntryStatus status, IStringLocalizer? localizer = null) => Show(localizer, status switch
    {
        QueueEntryStatus.Waiting => "Waiting",
        QueueEntryStatus.Called => "Called",
        QueueEntryStatus.InConsultation => "In consultation",
        QueueEntryStatus.Completed => "Completed",
        QueueEntryStatus.Cancelled => "Cancelled",
        QueueEntryStatus.NoShow => "No-show",
        _ => status.ToString()
    });

    internal static string Show(IStringLocalizer? localizer, string text) => localizer is null ? text : localizer[text].Value;
}
