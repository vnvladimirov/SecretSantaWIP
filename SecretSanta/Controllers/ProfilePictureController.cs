using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SecretSanta.Models;

namespace SecretSanta.Controllers
{
    [Authorize]
    public class ProfilePictureController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly string _storagePath;

        public ProfilePictureController(
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;

            _storagePath = Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "ProfilePictures");
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Current()
        {
            var user = await _userManager.GetUserAsync(User);

            var fileName = user?.ProfilePicturePath;

            if (string.IsNullOrWhiteSpace(fileName))
            {
                return NotFound();
            }

            if (fileName != Path.GetFileName(fileName) ||
                !fileName.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ||
                !Guid.TryParseExact(
                    Path.GetFileNameWithoutExtension(fileName),
                    "N",
                    out _))
            {
                return NotFound();
            }

            var filePath = Path.Combine(_storagePath, fileName);

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            return PhysicalFile(filePath, "image/webp");
        }
    }
}