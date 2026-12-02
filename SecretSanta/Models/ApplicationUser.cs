using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
namespace SecretSanta.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(50)]
    public string? DisplayName { get; set; }
    [MaxLength(256)]
    public string? ProfilePicturePath { get; set; }
}
