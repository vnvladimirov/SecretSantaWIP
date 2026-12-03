using System;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using SecretSanta.Exceptions;
using Microsoft.Extensions.Logging;
using SecretSanta.Services;


namespace SecretSanta.Areas.Identity.Pages.Account
{   
    [AllowAnonymous]
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IApplicationEmailSender _emailSender;
        private readonly IEmailTemplateService _emailTemplateService;
        private readonly ILogger<ForgotPasswordModel> _logger;
        private readonly IApplicationUrlService _applicationUrlService;

        public ForgotPasswordModel(
            UserManager<ApplicationUser> userManager,
            IApplicationEmailSender emailSender,
            IEmailTemplateService emailTemplateService,
            ILogger<ForgotPasswordModel> logger,
            IApplicationUrlService applicationUrlService)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _emailTemplateService = emailTemplateService;
            _logger = logger;
            _applicationUrlService = applicationUrlService;
        }



        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [EmailAddress]
            public string Email { get; set; }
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
                !await _userManager.IsEmailConfirmedAsync(user))
            {
                // Do not disclose whether the account exists
                // or whether its email address is confirmed.
                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            var code = await _userManager
                .GeneratePasswordResetTokenAsync(user);

            code = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(code));


            var callbackUrl = _applicationUrlService.GeneratePageUrl(
                "/Account/ResetPassword",
                values: new
                {
                    area = "Identity",
                    code = code
                });


            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                _logger.LogError(
                    "Unable to generate password reset URL.");
            }
            else
            {
                try
                {
                    var emailContent =
                        _emailTemplateService
                            .CreatePasswordReset(callbackUrl);

                    await _emailSender.SendEmailAsync(
                        Input.Email,
                        emailContent);
                }
                catch (EmailDeliveryException)
                {
                    // The SMTP service has already logged the failure.
                    // Preserve the generic response to prevent
                    // disclosing whether the account exists.
                }
            }

            return RedirectToPage("./ForgotPasswordConfirmation");
        }
    }
}

