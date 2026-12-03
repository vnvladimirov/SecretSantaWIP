
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using SecretSanta.Exceptions;
using SecretSanta.Services;


namespace SecretSanta.Areas.Identity.Pages.Account.Manage
{
    public class EmailModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IApplicationEmailSender _emailSender;
        private readonly IEmailTemplateService _emailTemplateService;
        private readonly ILogger<EmailModel> _logger;
        private readonly IApplicationUrlService _applicationUrlService;


        public EmailModel(
            UserManager<ApplicationUser> userManager,
            IApplicationEmailSender emailSender,
            IEmailTemplateService emailTemplateService,
            ILogger<EmailModel> logger,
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
        public string Email { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public bool IsEmailConfirmed { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string StatusMessage { get; set; }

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
            [Display(Name = "New email")]
            public string NewEmail { get; set; }
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            var email = await _userManager.GetEmailAsync(user);
            Email = email;

            Input = new InputModel
            {
                NewEmail = string.Empty
            };

            IsEmailConfirmed = await _userManager.IsEmailConfirmedAsync(user);
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            await LoadAsync(user);
            return Page();
        }


        public async Task<IActionResult> OnPostChangeEmailAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    $"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            if (!ModelState.IsValid)
            {
                await LoadAsync(user);
                return Page();
            }

            var email = await _userManager.GetEmailAsync(user);

            if (string.Equals(
                Input.NewEmail,
                email,
                StringComparison.OrdinalIgnoreCase))
            {
                StatusMessage = "Your email is unchanged.";

                return RedirectToPage();
            }

            var userId = await _userManager.GetUserIdAsync(user);

            var code = await _userManager
                .GenerateChangeEmailTokenAsync(user, Input.NewEmail);

            code = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(code));


            var callbackUrl = _applicationUrlService.GeneratePageUrl(
                "/Account/ConfirmEmailChange",
                values: new
                {
                    area = "Identity",
                    userId = userId,
                    email = Input.NewEmail,
                    code = code
                });


            if (string.IsNullOrWhiteSpace(callbackUrl))
            {
                _logger.LogError(
                    "Unable to generate email change confirmation URL.");

                StatusMessage =
                    "Error: We couldn't generate the confirmation link. " +
                    "Please try again later.";

                return RedirectToPage();
            }

            try
            {
                var emailContent =
                    _emailTemplateService
                        .CreateEmailChange(callbackUrl);

                await _emailSender.SendEmailAsync(
                    Input.NewEmail,
                    emailContent);

                StatusMessage =
                    "Confirmation link to change email sent. " +
                    "Please check your new email address.";
            }
            catch (EmailDeliveryException)
            {
                StatusMessage =
                    "Error: We couldn't send the confirmation email. " +
                    "Your current email address has not been changed. " +
                    "Please try again later.";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostSendVerificationEmailAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound(
                    $"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            if (await _userManager.IsEmailConfirmedAsync(user))
            {
                StatusMessage =
                    "Your email address is already verified.";

                return RedirectToPage();
            }

            var userId = await _userManager.GetUserIdAsync(user);

            var email = await _userManager.GetEmailAsync(user);

            if (string.IsNullOrWhiteSpace(email))
            {
                StatusMessage =
                    "Error: Your account does not have a valid email address.";

                return RedirectToPage();
            }

            var code = await _userManager
                .GenerateEmailConfirmationTokenAsync(user);

            code = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(code));

            var callbackUrl = _applicationUrlService.GeneratePageUrl(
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
                    "Unable to generate email verification URL.");

                StatusMessage =
                    "Error: We couldn't generate the verification link. " +
                    "Please try again later.";

                return RedirectToPage();
            }

            try
            {
                var emailContent =
                    _emailTemplateService
                        .CreateEmailConfirmation(callbackUrl);

                await _emailSender.SendEmailAsync(
                    email,
                    emailContent);

                StatusMessage =
                    "Verification email sent. Please check your email.";
            }
            catch (EmailDeliveryException)
            {
                StatusMessage =
                    "Error: We couldn't send the verification email. " +
                    "Please try again later.";
            }

            return RedirectToPage();
        }
    }
}
