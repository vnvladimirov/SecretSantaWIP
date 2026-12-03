using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SecretSanta.Models;
using SecretSanta.Security;

namespace SecretSanta.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ConfirmEmailModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private const string FailureMessage =
            "Error: This confirmation link is invalid or has expired. " +
            "Please request a new confirmation email.";

        public ConfirmEmailModel(
            UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [TempData]
        public string StatusMessage { get; set; }

        public async Task<IActionResult> OnGetAsync(
            string userId,
            string code)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                !SecurityTokenDecoder.TryDecode(
                    code,
                    out var decodedToken))
            {
                StatusMessage = FailureMessage;

                return Page();
            }

            var user = await _userManager
                .FindByIdAsync(userId);

            if (user == null)
            {
                StatusMessage = FailureMessage;

                return Page();
            }

            var result = await _userManager
                .ConfirmEmailAsync(user, decodedToken);

            StatusMessage = result.Succeeded
                ? "Thank you for confirming your email."
                : FailureMessage;

            return Page();
        }
    }
}
