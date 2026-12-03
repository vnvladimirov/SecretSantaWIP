
#nullable disable

using System;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using SecretSanta.Exceptions;
using SecretSanta.Services;

namespace SecretSanta.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ResendEmailConfirmationModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IApplicationEmailSender _emailSender;
        private readonly IEmailTemplateService _emailTemplateService;
        private readonly IApplicationUrlService _applicationUrlService;
        private readonly ILogger<ResendEmailConfirmationModel> _logger;

        private const string ConfirmationRequestMessage =
            "If an unverified account exists for this email address, " +
            "you should receive a confirmation email shortly. " +
            "Please check your inbox and spam folder. " +
            "If no email arrives, try again later.";

        public ResendEmailConfirmationModel(
            UserManager<ApplicationUser> userManager,
            IApplicationEmailSender emailSender,
            IEmailTemplateService emailTemplateService,
            IApplicationUrlService applicationUrlService,
            ILogger<ResendEmailConfirmationModel> logger)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _emailTemplateService = emailTemplateService;
            _applicationUrlService = applicationUrlService;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        [TempData]
        public string StatusMessage { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await _userManager
                .FindByEmailAsync(Input.Email);

            if (user == null ||
                await _userManager.IsEmailConfirmedAsync(user))
            {
                StatusMessage = ConfirmationRequestMessage;

                return RedirectToPage();
            }

            var userId = await _userManager
                .GetUserIdAsync(user);

            var code = await _userManager
                .GenerateEmailConfirmationTokenAsync(user);

            code = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(code));

            var callbackUrl =
                _applicationUrlService.GeneratePageUrl(
                    "/Account/ConfirmEmail",
                    values: new
                    {
                        area = "Identity",
                        userId = userId,
                        code = code
                    });

            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                _logger.LogError(
                    "Unable to generate resend confirmation URL.");
            }
            else
            {
                try
                {
                    var emailContent =
                        _emailTemplateService
                            .CreateEmailConfirmation(callbackUrl);

                    await _emailSender.SendEmailAsync(
                        Input.Email,
                        emailContent);
                }
                catch (EmailDeliveryException)
                {
                    // The SMTP service has already logged the failure.
                    // Preserve the generic response.
                }
            }

            StatusMessage = ConfirmationRequestMessage;

            return RedirectToPage();
        }
    }
}
