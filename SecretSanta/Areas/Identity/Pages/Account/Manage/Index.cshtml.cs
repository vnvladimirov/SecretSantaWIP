
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SecretSanta.Models;
using SecretSanta.Services;

namespace SecretSanta.Areas.Identity.Pages.Account.Manage
{
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IProfilePictureService _profilePictureService;
        private readonly ILogger<IndexModel> _logger;

        public IndexModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IProfilePictureService profilePictureService,
            ILogger<IndexModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _profilePictureService = profilePictureService;
            _logger = logger;
        }

        public string Username { get; set; } = string.Empty;

        public string? ProfilePicturePath { get; set; }

        [BindProperty]
        public IFormFile? ProfilePicture { get; set; }

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [StringLength(50, ErrorMessage =
                "Your display name cannot exceed 50 characters.")]
            [Display(Name = "Display name")]
            public string? DisplayName { get; set; }
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            Username = await _userManager.GetUserNameAsync(user)
                ?? string.Empty;

            ProfilePicturePath = user.ProfilePicturePath;

            Input = new InputModel
            {
                DisplayName = user.DisplayName
            };
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound();
            }

            await LoadAsync(user);

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound();
            }

            Username = await _userManager.GetUserNameAsync(user)
                ?? string.Empty;

            ProfilePicturePath = user.ProfilePicturePath;

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var displayName = Input.DisplayName?.Trim();

            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = null;
            }

            if (user.DisplayName != displayName)
            {
                user.DisplayName = displayName;

                var result = await _userManager.UpdateAsync(user);

                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty, error.Description);
                    }

                    return Page();
                }

                await _signInManager.RefreshSignInAsync(user);
            }

            StatusMessage = "Your profile has been updated.";

            return RedirectToPage();
        }
        public async Task<IActionResult> OnPostUploadAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound();
            }

            if (ProfilePicture == null)
            {
                StatusMessage = "Error: Please select an image.";
                return RedirectToPage();
            }

            var oldPicture = user.ProfilePicturePath;
            string newPicture;

            try
            {
                newPicture = await _profilePictureService.SaveAsync(
                    ProfilePicture,
                    HttpContext.RequestAborted);
            }
            catch (InvalidDataException ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                return RedirectToPage();
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Profile picture upload failed.");

                StatusMessage = "Error: Unable to save the image.";
                return RedirectToPage();
            }

            user.ProfilePicturePath = newPicture;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                await TryDeletePictureAsync(newPicture);

                StatusMessage = "Error: Unable to update your profile picture.";
                return RedirectToPage();
            }

            await TryDeletePictureAsync(oldPicture);

            StatusMessage = "Your profile picture has been updated.";

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostRemoveAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound();
            }

            var oldPicture = user.ProfilePicturePath;

            if (string.IsNullOrWhiteSpace(oldPicture))
            {
                return RedirectToPage();
            }

            user.ProfilePicturePath = null;

            var result = await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                StatusMessage = "Error: Unable to remove your profile picture.";
                return RedirectToPage();
            }

            await TryDeletePictureAsync(oldPicture);

            StatusMessage = "Your profile picture has been removed.";

            return RedirectToPage();
        }

        private async Task TryDeletePictureAsync(string? fileName)
        {
            try
            {
                await _profilePictureService.DeleteAsync(fileName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Unable to delete profile picture {FileName}.",
                    fileName);
            }
        }

    }
}
