using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.Models;

public sealed class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Enter your mobile number (patients) or your staff username.")]
    [StringLength(256, ErrorMessage = "That is too long to be a mobile number or an email address.")]
    [Display(Name = "Mobile number or email")]
    public string UserName { get; set; } = string.Empty;
}
