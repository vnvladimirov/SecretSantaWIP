// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using Microsoft.AspNetCore.WebUtilities;
using SecretSanta.Security;
using System.Text;
#nullable disable

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SecretSanta.Models;
using SecretSanta.Services;

namespace SecretSanta.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ConfirmEmailChangeModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private const string FailureMessage =
             "Error: This email change link is invalid or has expired. " +
             "Please request a new confirmation email.";

        public ConfirmEmailChangeModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string StatusMessage { get; set; }
        public async Task<IActionResult> OnGetAsync(
            string userId,
            string email,
            string code)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(email) ||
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

            var result = await _userManager.ChangeEmailAsync(
                user,
                email,
                decodedToken);

            if (!result.Succeeded)
            {
                StatusMessage = FailureMessage;

                return Page();
            }

            var setUserNameResult = await _userManager
                .SetUserNameAsync(user, email);

            if (!setUserNameResult.Succeeded)
            {
                StatusMessage =
                    "Error: Your email was changed, but your username " +
                    "could not be updated. Please contact support.";

                return Page();
            }

            var signedInUserId = _userManager.GetUserId(User);

            if (User.Identity?.IsAuthenticated == true &&
                string.Equals(
                    signedInUserId,
                    userId,
                    StringComparison.Ordinal))
            {
                await _signInManager.RefreshSignInAsync(user);
            }

            StatusMessage =
                "Thank you for confirming your email change.";

            return Page();
        }

    }
}
