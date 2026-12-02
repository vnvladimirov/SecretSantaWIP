
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SecretSanta.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterConfirmationModel : PageModel
    {
        public string Email { get; private set; } = string.Empty;

        [TempData]
        public bool EmailDeliveryFailed { get; set; }

        public IActionResult OnGet(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToPage("/Account/Register");
            }

            Email = email;

            return Page();
        }
    }
}
